using System.Diagnostics;
using System.Text.Json;
using mooSQL.data;
using sailflow.data;
using sailflow.assignee;
using sailflow.hosting;
using sailflow.utils;
using sailflow.result;
using sailflow.service;
using sailflow.storage;
using sailflow.xml;

namespace sailflow.assignee.Job;

/// <summary>
/// 消费 Kind=<see cref="HookOutboxKinds.AssigneeAutoApprove"/> 的锚点；
/// 找 Waiting 待办后走 <c>RunProcess</c>（与手动同意同路径）；失败则 Failed，待办保留。
/// </summary>
public sealed class AutoApproveAnchorWorker
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public AutoApproveAnchorWorker(SailClient sail, AutoApproveAnchorOptions? options = null)
    {
        Sail = sail ?? throw new ArgumentNullException(nameof(sail));
        Options = options ?? new AutoApproveAnchorOptions();
    }

    public SailClient Sail { get; }
    public AutoApproveAnchorOptions Options { get; }

    public int ProcessPending(int? limit = null, CancellationToken cancellationToken = default) =>
        ProcessPendingAsync(limit, cancellationToken).GetAwaiter().GetResult();

    public Task<int> ProcessPendingAsync(int? limit = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var batch = limit ?? Options.BatchSize;
        IList<HookOutboxEntity> claimed;
        var om = Sail.ManagerFactory.HookOutbox;

        using (var claimKit = Sail.UseRunSQL())
        {
            claimKit.beginTransaction();
            var now = DateTime.UtcNow;
            om.ReclaimStaleProcessing(claimKit, now.AddSeconds(-Math.Max(Options.LeaseSeconds, 30)), now);
            claimed = om.TryClaimPending(
                claimKit,
                batch,
                Options.MaxAttempts,
                Options.LeaseSeconds,
                HookOutboxKinds.AssigneeAutoApprove);
            claimKit.commit();
        }

        var processed = 0;
        foreach (var row in claimed)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                ProcessOne(row, cancellationToken);
                processed++;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[Assignee.AutoApprove] row={0} failed: {1}", row.TaskId, ex.Message);
                using var kit = Sail.UseRunSQL();
                kit.beginTransaction();
                try
                {
                    om.MarkFailed(kit, row, ex.Message, Options.MaxAttempts);
                    kit.commit();
                }
                catch
                {
                    /* 未 commit 即 Dispose */
                }
            }
        }

        return Task.FromResult(processed);
    }

    void ProcessOne(HookOutboxEntity row, CancellationToken ct)
    {
        var om = Sail.ManagerFactory.HookOutbox;
        var anchor = Deserialize(row);
        if (anchor == null || string.IsNullOrWhiteSpace(anchor.ProcessInstanceId) || string.IsNullOrWhiteSpace(anchor.ActivityId))
        {
            TerminalSkip(om, row, "Invalid AutoApproveAnchor payload (need ProcessInstanceId+ActivityId).");
            return;
        }

        // Outbox 列优先于 Payload（CreateNewTask 回写）
        if (!string.IsNullOrWhiteSpace(row.ActivityInstanceId))
            anchor.ActivityInstanceId = row.ActivityInstanceId;

        TaskEntity? task;
        string versionHint;
        string userId;
        Dictionary<string, string> dyn;

        using (var probeKit = Sail.UseRunSQL())
        {
            var sibling = probeKit.useSQL();

            if (!IsProcessInstanceRunnable(sibling, anchor.ProcessInstanceId))
            {
                if (IsProcessInstanceTerminal(sibling, anchor.ProcessInstanceId)
                    || IsAnchorTargetAlreadyLeft(sibling, anchor))
                {
                    MarkDone(om, row, alreadyDone: true);
                    return;
                }

                TerminalSkip(om, row,
                    AssigneeReasonCodes.AutoApproveSkipped + ": process instance not running.");
                return;
            }

            // 幂等：上一轮 Run 已成功但 MarkSucceeded 前崩溃 → lease 回收后目标已离开
            if (IsAnchorTargetAlreadyLeft(sibling, anchor))
            {
                MarkDone(om, row, alreadyDone: true);
                return;
            }

            task = FindWaitingTask(sibling, anchor);
            if (task == null)
            {
                using var kit = Sail.UseRunSQL();
                kit.beginTransaction();
                if ((row.Attempt ?? 0) + 1 >= Options.MaxAttempts)
                {
                    om.MarkSkipped(kit, row,
                        AssigneeReasonCodes.AutoApproveSkipped
                        + ": no Waiting task after retries.");
                }
                else
                {
                    row.Attempt = (row.Attempt ?? 0) + 1;
                    om.Postpone(kit, row, Options.RetryWhenNoTask, "Waiting task not visible yet.");
                }

                kit.commit();
                return;
            }

            if (!IsTaskActivityReady(sibling, task))
            {
                using var kit = Sail.UseRunSQL();
                kit.beginTransaction();
                if ((row.Attempt ?? 0) + 1 >= Options.MaxAttempts)
                {
                    om.MarkSkipped(kit, row,
                        AssigneeReasonCodes.AutoApproveSkipped + ": activity not Ready/Waiting.");
                }
                else
                {
                    row.Attempt = (row.Attempt ?? 0) + 1;
                    om.Postpone(kit, row, Options.RetryWhenNoTask, "Activity instance not ready yet.");
                }

                kit.commit();
                return;
            }

            versionHint = string.IsNullOrWhiteSpace(anchor.Version)
                ? ResolveVersionByProcessInstance(sibling, anchor.ProcessInstanceId)
                : anchor.Version!;

            userId = !string.IsNullOrWhiteSpace(anchor.PreferUserId)
                ? anchor.PreferUserId!
                : task.SignId;
            if (string.IsNullOrWhiteSpace(userId))
                userId = "system.autoApprove";

            var trackSource = MapTrackSource(anchor.StrategyCode);
            dyn = new Dictionary<string, string>
            {
                ["sail.autoApprove"] = "1",
                ["sail.autoApprove.strategy"] = anchor.StrategyCode ?? "",
                ["sail.comment"] = string.IsNullOrWhiteSpace(anchor.Reason)
                    ? "策略自动通过（Assignee AutoApprove Job）"
                    : anchor.Reason!,
                [TrackContextKeys.TrackSource] = trackSource
            };
            if (userId.StartsWith("__sail_policy_", StringComparison.OrdinalIgnoreCase))
                dyn["sail.policySkip"] = "1";

            var stillWaiting = FindWaitingTask(sibling, anchor);
            if (stillWaiting == null || stillWaiting.TaskId != task.TaskId)
            {
                if (IsAnchorTargetAlreadyLeft(sibling, anchor))
                    MarkDone(om, row, alreadyDone: true);
                else
                    TerminalSkip(om, row,
                        AssigneeReasonCodes.AutoApproveSkipped + ": waiting task disappeared before Run.");
                return;
            }
        } // 释放 probe 连接后再 Run

        var wf = new WorkflowService(Sail);
        var context = new FlowCommandContext
        {
            UserId = userId,
            UserName = anchor.PreferUserName ?? task!.SignName ?? userId,
            ProcessId = anchor.ProcessId ?? task.ProcessId,
            Version = string.IsNullOrWhiteSpace(anchor.Version) ? versionHint : anchor.Version,
            ProcessInstanceId = anchor.ProcessInstanceId ?? task.ProcessInstanceId,
            TaskId = task.TaskId,
            BizChannel = task.BizChannel,
            BizPK = task.BizPK,
            DynamicVariables = dyn,
            Conditions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [TrackContextKeys.TrackSource] = dyn.TryGetValue(TrackContextKeys.TrackSource, out var src)
                    ? src
                    : TrackSources.SystemAuto
            }
        };
        // P1-R3-4：系统 Job 写 trackSource 须 Elevate，引擎才承认非 User 归因
        context.ElevateAdminOps();
        AttachDesignNextHops(wf, context);
        var exec = wf.RunProcess(context);

        ct.ThrowIfCancellationRequested();

        using (var kit = Sail.UseRunSQL())
        {
            kit.beginTransaction();
            if (exec.Status == WfExecutedStatus.Success)
            {
                om.MarkSucceeded(kit, row);
            }
            else
            {
                // Run「业务失败」但目标已离开 → 按已成功幂等收口，避免二次 Run
                if (IsAnchorTargetAlreadyLeft(kit.useSQL(), anchor))
                {
                    om.MarkSucceeded(kit, row);
                }
                else
                {
                    var msg = AssigneeReasonCodes.AutoApproveFailed + ": "
                              + (exec.Message ?? exec.Status.ToString());
                    if (!string.IsNullOrEmpty(exec.ReasonCode))
                        msg += " ReasonCode=" + exec.ReasonCode;
                    om.MarkFailed(kit, row, msg, Options.MaxAttempts);
                }
            }

            kit.commit();
        }
    }

    void TerminalSkip(IHookOutboxManager om, HookOutboxEntity row, string note)
    {
        using var kit = Sail.UseRunSQL();
        kit.beginTransaction();
        om.MarkSkipped(kit, row, note);
        kit.commit();
    }

    void MarkDone(IHookOutboxManager om, HookOutboxEntity row, bool alreadyDone)
    {
        using var kit = Sail.UseRunSQL();
        kit.beginTransaction();
        om.MarkSucceeded(kit, row);
        kit.commit();
        if (alreadyDone)
        {
            Trace.TraceInformation(
                "[Assignee.AutoApprove] row={0} already advanced → MarkSucceeded (idempotent)",
                row.TaskId);
        }
    }

    AutoApproveAnchor? Deserialize(HookOutboxEntity row)
    {
        if (string.IsNullOrWhiteSpace(row.PayloadJson))
            return null;
        try
        {
            return JsonSerializer.Deserialize<AutoApproveAnchor>(row.PayloadJson, JsonOptions);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning("[Assignee.AutoApprove] deserialize failed: {0}", ex.Message);
            return null;
        }
    }

    TaskEntity? FindWaitingTask(SQLBuilder kit, AutoApproveAnchor anchor)
    {
        var open = Sail.Storages.GetRequired<ITaskStorage>()
            .ListOpenByProcessInstance(kit, anchor.ProcessInstanceId);
        var list = open
            .Where(t => t.TaskState == (short)TaskStateEnum.Waiting
                        && string.Equals(t.ActivityId, anchor.ActivityId, StringComparison.Ordinal))
            .ToList();
        if (list.Count == 0)
            return null;

        if (!string.IsNullOrWhiteSpace(anchor.TaskId))
            return list.FirstOrDefault(x => x.TaskId == anchor.TaskId);

        if (!string.IsNullOrWhiteSpace(anchor.PreferUserId))
        {
            return list.FirstOrDefault(x =>
                string.Equals(x.SignId, anchor.PreferUserId, StringComparison.OrdinalIgnoreCase));
        }

        return list.Count == 1 ? list[0] : null;
    }

    bool IsProcessInstanceRunnable(SQLBuilder kit, string processInstanceId)
    {
        try
        {
            var pi = LoadProcessInstance(kit, processInstanceId);
            if (pi == null)
                return false;
            return pi.ProcessState == (short)ProcessStateEnum.Running
                   || pi.ProcessState == (short)ProcessStateEnum.Ready;
        }
        catch (Exception ex)
        {
            Trace.TraceWarning("[Assignee.AutoApprove] read ProcessInstance failed: {0}", ex.Message);
            return false;
        }
    }

    bool IsProcessInstanceTerminal(SQLBuilder kit, string processInstanceId)
    {
        try
        {
            var pi = LoadProcessInstance(kit, processInstanceId);
            if (pi == null)
                return false;
            return pi.ProcessState == (short)ProcessStateEnum.Completed
                   || pi.ProcessState == (short)ProcessStateEnum.Discarded
                   || pi.ProcessState == (short)ProcessStateEnum.Canceled
                   || pi.ProcessState == (short)ProcessStateEnum.Terminated;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 目标活动已离开 Ready（Completed 等）且无 Waiting 待办 → 视为已代办成功（幂等）。
    /// </summary>
    bool IsAnchorTargetAlreadyLeft(SQLBuilder kit, AutoApproveAnchor anchor)
    {
        try
        {
            var aiStore = Sail.Storages.GetRequired<IActivityInstanceStorage>();
            if (!string.IsNullOrWhiteSpace(anchor.ActivityInstanceId))
            {
                var act = aiStore.GetById(kit, anchor.ActivityInstanceId);
                if (act == null)
                    return false;
                return IsLeftReady(act.ActivityState);
            }

            var list = aiStore.ListByProcessInstance(kit, anchor.ProcessInstanceId)
                .Where(x => string.Equals(x.ActivityId, anchor.ActivityId, StringComparison.Ordinal))
                .ToList();
            if (list.Count == 0)
                return false;

            var anyReady = list.Any(x =>
                x.ActivityState == (short)ActivityStateEnum.Ready
                || x.ActivityState == (short)ActivityStateEnum.Suspended);
            if (anyReady)
                return false;

            return list.Any(x => IsLeftReady(x.ActivityState));
        }
        catch (Exception ex)
        {
            Trace.TraceWarning("[Assignee.AutoApprove] IsAnchorTargetAlreadyLeft: {0}", ex.Message);
            return false;
        }
    }

    static bool IsLeftReady(short? state) =>
        state == (short)ActivityStateEnum.Completed
        || state == (short)ActivityStateEnum.Withdrawed
        || state == (short)ActivityStateEnum.Sendbacked
        || state == (short)ActivityStateEnum.Cancelled
        || state == (short)ActivityStateEnum.Terminated;

    bool IsTaskActivityReady(SQLBuilder kit, TaskEntity task)
    {
        if (string.IsNullOrWhiteSpace(task.ActivityInstanceId))
            return true;
        try
        {
            var act = Sail.Storages.GetRequired<IActivityInstanceStorage>()
                .GetById(kit, task.ActivityInstanceId);
            if (act == null)
                return false;
            return act.ActivityState == (short)ActivityStateEnum.Ready
                   || act.ActivityState == (short)ActivityStateEnum.Suspended;
        }
        catch (Exception ex)
        {
            Trace.TraceWarning("[Assignee.AutoApprove] read ActivityInstance failed: {0}", ex.Message);
            return true;
        }
    }

    ProcessInstanceEntity? LoadProcessInstance(SQLBuilder kit, string processInstanceId)
    {
        return Sail.Storages.GetRequired<IProcessInstanceStorage>()
            .GetById(kit, processInstanceId);
    }

    string ResolveVersionByProcessInstance(SQLBuilder kit, string processInstanceId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(processInstanceId))
                return "1";
            var pi = LoadProcessInstance(kit, processInstanceId);
            return string.IsNullOrWhiteSpace(pi?.Version) ? "1" : pi!.Version;
        }
        catch
        {
            return "1";
        }
    }

    /// <summary>
    /// 系统代办 Run 须写入下一跳活动键。引擎按 <c>NextActivityPerformers.ContainsKey</c> 过滤下一树；
    /// 空名单交给设计期 Resolve（与人工同意未点名下一岗同口径）。
    /// </summary>
    public static void AttachDesignNextHops(IWorkflowService wf, FlowCommandContext context)
    {
        ArgumentNullException.ThrowIfNull(wf);
        ArgumentNullException.ThrowIfNull(context);
        if (context.NextActivityPerformers is { Count: > 0 })
            return;

        IList<NodeView> next;
        try
        {
            next = wf.GetNextActivityTree(context, context.Conditions) ?? Array.Empty<NodeView>();
        }
        catch
        {
            next = Array.Empty<NodeView>();
        }

        var map = new Dictionary<string, PerformerList>(StringComparer.OrdinalIgnoreCase);
        foreach (var node in next)
        {
            if (node is null || string.IsNullOrWhiteSpace(node.ActivityId))
                continue;
            map[node.ActivityId] = new PerformerList();
        }

        if (map.Count == 0)
            map["EndEvent_1"] = new PerformerList();

        context.NextActivityPerformers = map;
    }

    /// <summary>策略码 → Track.Source，供批示墙落款「系统」+ Source 角标。</summary>
    static string MapTrackSource(string? strategyCode)
    {
        if (string.Equals(strategyCode, "SameAsStarterSkip", StringComparison.OrdinalIgnoreCase))
            return TrackSources.SameUserSkip;
        if (string.Equals(strategyCode, "EmptySkip", StringComparison.OrdinalIgnoreCase))
            return TrackSources.EmptyAssign;
        if (string.Equals(strategyCode, "Timeout", StringComparison.OrdinalIgnoreCase))
            return TrackSources.Timeout;
        return TrackSources.SystemAuto;
    }
}
