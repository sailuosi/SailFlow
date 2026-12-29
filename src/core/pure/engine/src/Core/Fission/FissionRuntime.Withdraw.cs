using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.result;
using sailflow.storage;
using sailflow.utils;

namespace sailflow.run;

public static partial class FissionRuntime
{
    // 已办结批次中，WaitAll 的通过行保留 InPack，部分放行的通过行为 Released。
    internal static bool CanReopenPassed(string state)
        => Same(state, StateInPack) || Same(state, StateReleased);

    // 返签是新的办理波次。保留原群和历史，全部已通过行交给同一个新群。
    internal static void ReopenPassed(SailClient sail, SQLBuilder kit, ProcessInstanceEntity pi,
        ActivityInstanceEntity target, FlowCommandContext ctx)
    {
        var id = pi.ProcessInstanceId;
        if (!IsFissionInstance(sail, kit, id)) return;
        var store = sail.Storages.GetRequired<IFissionCohortStorage>();
        store.LockBatch(kit, id, sail.Clock.Now);
        var groups = store.ListByProcessInstance(kit, id);
        var root = groups.Single(g => string.IsNullOrEmpty(g.ParentId));
        var table = ResolveBatchTable(sail, kit, pi.ProcessId, id);
        var rows = sail.Storages.GetRequired<IFissionItemStorage>().ListByProcessInstance(kit, id, table)
            .Where(row => CanReopenPassed(row.State)).ToList();
        if (rows.Count == 0 || groups.Any(g => Same(g.State, CohortLive) || Same(g.State, "Parallel")))
            throw new WorkflowException("返签需要已办结且有通过行的批次。");
        var now = sail.Clock.Now;
        var group = CreateChildCohort(sail, kit, root, new FissionGroup { Items = rows, Verb = "Approve" }, now);
        group.Generation = rows.Max(i => i.Generation) ?? 0;
        group.ActivityInstanceId = target.ActivityInstanceId;
        store.Update(kit, group);
        target.FissionCohortId = ctx.CohortId = group.FissionCohortId;
        sail.Storages.GetRequired<IActivityInstanceStorage>().Update(kit, target);
        foreach (var row in rows)
        {
            row.State = StateInPack;
            row.Frozen = 0;
        }
        ReassignItems(sail, kit, group, rows, "Approve", now);
        SaveVar(sail, kit, pi, VarJoinReleased, "0");
        SaveVar(sail, kit, pi, VarJoinReleased + "." + target.ActivityId, "0");
    }

    sealed class SplitSnapshot
    {
        public SplitSnapshot() { }
        public string Parent { get; set; }
        public List<string> InternalTasks { get; set; } = new();
        public List<string> Children { get; set; } = new();
        public Dictionary<string, string> States { get; set; }
        public Dictionary<string, string> Activities { get; set; }
    }

    static SplitSnapshot CaptureSplit(SailClient sail, SQLBuilder kit, FissionCohortEntity parent) => new()
    {
        Parent = parent.FissionCohortId,
        States = ListCohortItems(sail, kit, parent).ToDictionary(i => i.FissionItemId, i => i.State)
    };

    static void SaveSplit(SailClient sail, SQLBuilder kit, FlowCommandContext ctx, FissionCohortEntity parent, SplitSnapshot snapshot)
    {
        var pi = sail.ManagerFactory.ProcessInstances.GetById(kit, parent.ProcessInstanceId);
        if (pi.ProcessState != (short)ProcessStateEnum.Running) return;
        snapshot.Activities = snapshot.Children.ToDictionary(id => id, id => ReloadCohort(sail, kit, id).ActivityInstanceId);
        SaveVar(sail, kit, pi, "sail.fissionUndo." + ctx.TaskId, JsonSerializer.Serialize(snapshot));
        foreach (var task in snapshot.InternalTasks)
            SaveVar(sail, kit, pi, "sail.fissionSource." + task, ctx.TaskId);
    }

    internal static string OriginalTask(SailClient sail, SQLBuilder kit, string id, string taskId)
        => GetVar(sail, kit, id, "sail.fissionSource." + taskId) ?? taskId;

    internal static bool HasSplit(SailClient sail, SQLBuilder kit, string id, string taskId)
        => !string.IsNullOrEmpty(GetVar(sail, kit, id, "sail.fissionUndo." + taskId));

    internal static void WithdrawSplit(SailClient sail, SQLBuilder kit, FlowCommandContext ctx,
        ActivityInstanceEntity source, WfExecutedResult result)
    {
        var id = source.ProcessInstanceId;
        var store = sail.Storages.GetRequired<IFissionCohortStorage>();
        store.LockBatch(kit, id, sail.Clock.Now);
        var json = GetVar(sail, kit, id, "sail.fissionUndo." + ctx.TaskId);
        var undo = JsonSerializer.Deserialize<SplitSnapshot>(json);
        undo.Activities = new Dictionary<string, string>(undo.Activities, StringComparer.OrdinalIgnoreCase);
        undo.States = new Dictionary<string, string>(undo.States, StringComparer.OrdinalIgnoreCase);
        var parent = store.GetById(kit, undo.Parent);
        var children = store.ListByProcessInstance(kit, id).Where(c => Same(c.ParentId, undo.Parent)
            && undo.Children.Contains(c.FissionCohortId, StringComparer.OrdinalIgnoreCase)).ToList();
        var history = sail.Storages.GetRequired<IFissionDecisionStorage>();
        var decisions = ResolveDecisionTable(sail, kit, source.ProcessId, id);
        var items = children.SelectMany(c => ListCohortItems(sail, kit, c)).ToList();
        if (parent == null || !Same(parent.ActivityInstanceId, source.ActivityInstanceId)
            || !Same(parent.ProcessInstanceId, id) || !Same(parent.State, CohortJoined)
            || children.Count != undo.Children.Count || items.Count != undo.States.Count
            || items.Any(i => !undo.States.ContainsKey(i.FissionItemId))
            || children.Any(c => (!Same(c.State, CohortLive) && !Same(c.State, CohortRejected))
                || !Same(c.ActivityInstanceId, undo.Activities[c.FissionCohortId]))
            || history.ListByProcessInstance(kit, id, decisions).Any(d =>
                undo.Children.Contains(d.FissionCohortId, StringComparer.OrdinalIgnoreCase)))
        {
            Reject(result, "FissionChildHandled", "子群已办理、已熔合或已撤回，无法恢复原群。");
            return;
        }
        foreach (var child in children)
        {
            var ai = sail.ManagerFactory.Activities.GetById(kit, child.ActivityInstanceId);
            if (ai != null && Same(child.State, CohortLive))
            {
                sail.ManagerFactory.Tasks.CloseAllOpenTasksOnActivity(kit, ai, ctx);
                sail.ManagerFactory.Activities.Cancel(kit, ai.ActivityInstanceId, ctx);
            }
            child.State = CohortCancelled;
            child.ItemCount = 0;
            store.Update(kit, child);
        }
        var table = ResolveBatchTable(sail, kit, source.ProcessId, id);
        foreach (var item in items)
        {
            var previousCohortId = item.FissionCohortId;
            item.FissionCohortId = parent.FissionCohortId;
            item.State = undo.States[item.FissionItemId];
            item.Frozen = (byte)(Same(item.State, StatePassedHold) ? 1 : 0);
            item.Generation = parent.Generation;
            item.UpdatedDateTime = sail.Clock.Now;
            UpdateMember(sail, kit, parent, item, table);
            history.Insert(kit, new FissionDecisionEntity
            {
                ProcessId = source.ProcessId, ProcessInstanceId = id, FissionCohortId = previousCohortId, TargetCohortId = parent.FissionCohortId,
                FissionItemId = item.FissionItemId, Verb = "Withdraw", Generation = item.Generation,
                CreatedDateTime = sail.Clock.Now, CreatedUserId = ctx.UserId, CreatedUserName = ctx.UserName
            }, decisions);
        }
        var reopened = CloneAi(sail, kit, source, ctx, parent.FissionCohortId, insertTasks: true);
        parent.ActivityInstanceId = reopened.ActivityInstanceId;
        parent.State = CohortLive;
        RefreshCount(sail, kit, parent);
        ctx.CohortId = parent.FissionCohortId;
        result.Status = WfExecutedStatus.Success;
    }

    internal static void AfterUniformWithdraw(SailClient sail, SQLBuilder kit, ActivityInstanceEntity source)
    {
        if (string.IsNullOrEmpty(source?.FissionCohortId)) return;
        var cohort = ReloadCohort(sail, kit, source.FissionCohortId);
        if (cohort == null || !Same(cohort.State, CohortLive))
            throw new WorkflowException("不能通过普通撤回恢复已关闭的裂变群。");
        var open = FindNewestOpenWorkItem(sail, kit, source.ProcessInstanceId, source.ActivityId, unboundOnly: true)
            ?? FindOpenAiForCohort(sail, kit, cohort);
        if (open == null || !Same(open.ActivityId, source.ActivityId))
            throw new WorkflowException("撤回后未找到本群待办。");
        open.FissionCohortId = cohort.FissionCohortId;
        sail.Storages.GetRequired<IActivityInstanceStorage>().Update(kit, open);
        cohort.ActivityInstanceId = open.ActivityInstanceId;
        cohort.Direction = DirForward;
        cohort.JoinHold = 0;
        var table = ResolveBatchTable(sail, kit, cohort.ProcessId, cohort.ProcessInstanceId);
        foreach (var item in ListCohortItems(sail, kit, cohort).Where(i => !IsTerminal(i.State)))
        {
            item.State = StateInPack;
            item.Frozen = 0;
            UpdateMember(sail, kit, cohort, item, table);
        }
        RefreshCount(sail, kit, cohort);
    }
}
