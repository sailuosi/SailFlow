using sailflow.biz.query;
using sailflow.data;
using sailflow.scenario.core.Model;
using sailflow.scenario.core.Pipeline;
using sailflow.utils;

namespace sailflow.scenario.engine;

public sealed partial class EngineScenarioHost
{
    void ExecuteQuery(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        if (string.IsNullOrWhiteSpace(step.Id))
            throw new InvalidOperationException($"query verb '{step.Verb}' requires step.id.");
        if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
            throw new InvalidOperationException($"{step.Verb} requires processInstanceId from start.");
        if (string.IsNullOrWhiteSpace(actor.UserId))
            throw new InvalidOperationException($"{step.Verb} requires actor UserId.");

        var verb = step.Verb.Trim();
        QueryCapture capture;
        try
        {
            capture = verb.ToLowerInvariant() switch
            {
                "queryready" => CaptureInbox(step, actor, ctx, completed: false),
                "querycompleted" => CaptureInbox(step, actor, ctx, completed: true),
                "querytaskview" => CaptureTaskView(step, actor, ctx),
                "querynextstep" => CaptureNextStep(step, actor, ctx),
                "querypreviousstep" => CapturePreviousStep(step, actor, ctx),
                _ => throw new NotSupportedException($"Host does not support verb '{step.Verb}' yet.")
            };
        }
        catch (Exception ex) when (step.AllowFailure)
        {
            ctx.Queries[step.Id!] = new QueryCapture
            {
                Verb = verb,
                Actor = step.Actor,
                UserId = actor.UserId,
                Error = ex.Message
            };
            throw;
        }

        ctx.Queries[step.Id!] = capture;
    }

    QueryCapture CaptureInbox(ScenarioStep step, ScenarioActor actor, RunContext ctx, bool completed)
    {
        var pageSize = ReadIntArg(step, "pageSize") ?? 20;
        var pageIndex = ReadIntArg(step, "pageIndex") ?? 1;
        var query = new TaskQuery
        {
            UserId = actor.UserId,
            BizPK = ctx.BizPK,
            ProcessId = ctx.ProcessId ?? ctx.Package.Process.ProcessId,
            Version = ctx.Version,
            PageSize = pageSize,
            PageIndex = pageIndex
        };

        var (items, total) = completed
            ? Queries.QueryCompletedTasksPaged(query)
            : Queries.QueryReadyTasksPaged(query);

        if (total > pageSize)
        {
            throw new InvalidOperationException(
                $"{step.Verb} page overflow: total={total} pageSize={pageSize}; refuse to assert a partial page.");
        }

        var related = RelatedPiSet(ctx);
        var filtered = (items ?? [])
            .Where(t => t is not null && related.Contains(t.ProcessInstanceId ?? ""))
            .Select(ToQueryItem)
            .ToList();

        return new QueryCapture
        {
            Verb = step.Verb.Trim(),
            Actor = step.Actor,
            UserId = actor.UserId,
            Items = filtered,
            Total = filtered.Count
        };
    }

    QueryCapture CaptureTaskView(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var bizPk = RequireBizPk(ctx);
        var processId = ctx.ProcessId ?? ctx.Package.Process.ProcessId
                        ?? throw new InvalidOperationException("queryTaskView requires processId.");
        TaskViewEntity? mine = null;
        Exception? mineError = null;
        try
        {
            mine = Wf.GetTaskView(bizPk, processId, actor.UserId);
        }
        catch (Exception ex)
        {
            // 知会 Keep：活动已 Completed 后 GetTaskOfMine 只认 AI Ready/Running，先记下再扫打开待办
            mineError = ex;
            mine = null;
        }

        if (mine is null || string.IsNullOrWhiteSpace(mine.TaskId))
        {
            var open = ListOpenTasks(ctx.ProcessInstanceId!, ctx.BizPK)
                .Where(t => string.Equals(t.UserId, actor.UserId, StringComparison.OrdinalIgnoreCase))
                .ToList();
            var picked = PreferWorkItemTask(open);
            if (picked is null || string.IsNullOrWhiteSpace(picked.TaskId))
            {
                if (mineError != null)
                    throw mineError;
                throw new InvalidOperationException(
                    $"queryTaskView GetTaskOfMine returned null actor={actor.UserId} bizPK={bizPk}");
            }

            mine = Wf.GetTaskView(picked.TaskId)
                   ?? throw new InvalidOperationException($"queryTaskView GetTaskView not found: {picked.TaskId}");
        }
        if (string.IsNullOrWhiteSpace(mine.TaskId))
            throw new InvalidOperationException("queryTaskView GetTaskOfMine returned empty TaskId.");

        var view = Wf.GetTaskView(mine.TaskId)
                   ?? throw new InvalidOperationException($"queryTaskView GetTaskView not found: {mine.TaskId}");
        if (!string.Equals(mine.TaskId, view.TaskId, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"queryTaskView TaskId mismatch: mine={mine.TaskId} view={view.TaskId}");
        }

        EnsureRelatedPi(ctx, view.ProcessInstanceId);
        var isLast = Queries.IsLastTask(view.TaskId);
        var item = ToQueryItem(view);
        return new QueryCapture
        {
            Verb = step.Verb.Trim(),
            Actor = step.Actor,
            UserId = actor.UserId,
            Items = [item],
            Total = 1,
            TaskView = item,
            IsLastTask = isLast
        };
    }

    QueryCapture CaptureNextStep(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var command = BuildQueryCommand(step, actor, ctx);
        var info = Wf.GetNextStepInfo(command, command.Conditions)
                   ?? throw new InvalidOperationException("queryNextStep GetNextStepInfo returned null.");
        return new QueryCapture
        {
            Verb = step.Verb.Trim(),
            Actor = step.Actor,
            UserId = actor.UserId,
            NextNodes = ToNodeItems(info.NextActivityRoleUserTree)
        };
    }

    QueryCapture CapturePreviousStep(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var command = BuildQueryCommand(step, actor, ctx);
        var info = Wf.GetPreviousStepInfo(command)
                   ?? throw new InvalidOperationException("queryPreviousStep GetPreviousStepInfo returned null.");
        return new QueryCapture
        {
            Verb = step.Verb.Trim(),
            Actor = step.Actor,
            UserId = actor.UserId,
            PreviousNodes = ToNodeItems(info.PreviousActivityRoleUserTree),
            HasGatewayPassed = info.HasGatewayPassed
        };
    }

    FlowCommandContext BuildQueryCommand(ScenarioStep step, ScenarioActor actor, RunContext ctx)
    {
        var bizPk = RequireBizPk(ctx);
        var processId = ctx.ProcessId ?? ctx.Package.Process.ProcessId
                        ?? throw new InvalidOperationException($"{step.Verb} requires processId.");
        var mine = Wf.GetTaskView(bizPk, processId, actor.UserId)
                   ?? throw new InvalidOperationException(
                       $"{step.Verb} GetTaskOfMine returned null actor={actor.UserId} bizPK={bizPk}");
        EnsureRelatedPi(ctx, mine.ProcessInstanceId);
        var command = CommandFromTaskView(actor, ctx, mine);
        MergeConditions(command, step, ctx);
        return command;
    }

    HashSet<string> RelatedPiSet(RunContext ctx)
        => ResolveRelatedProcessInstanceIds(ctx.ProcessInstanceId!, ctx.BizPK)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    void EnsureRelatedPi(RunContext ctx, string? processInstanceId)
    {
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return;
        if (!RelatedPiSet(ctx).Contains(processInstanceId))
        {
            throw new InvalidOperationException(
                $"query result processInstanceId={processInstanceId} is outside current scenario instance {ctx.ProcessInstanceId}.");
        }
    }

    static string RequireBizPk(RunContext ctx)
        => string.IsNullOrWhiteSpace(ctx.BizPK)
            ? throw new InvalidOperationException("query requires ctx.BizPK from start.")
            : ctx.BizPK!;

    static QueryTaskItem ToQueryItem(TaskViewEntity view) => new()
    {
        TaskId = view.TaskId,
        ProcessInstanceId = view.ProcessInstanceId,
        UserId = view.SignId,
        ActivityId = view.ActivityId,
        ActivityName = view.ActivityName,
        TaskState = FormatTaskState(view.TaskState)
    };

    static IReadOnlyList<QueryNodeItem> ToNodeItems(IList<NodeView>? nodes)
    {
        if (nodes is null || nodes.Count == 0)
            return [];
        return nodes
            .Where(n => n is not null)
            .Select(n => new QueryNodeItem
            {
                ActivityId = n.ActivityId,
                ActivityName = n.ActivityName,
                Disabled = n.Disabled,
                UserIds = n.Users == null
                    ? []
                    : n.Users.Where(u => u != null && !string.IsNullOrWhiteSpace(u.UserId))
                        .Select(u => u.UserId)
                        .ToList()
            })
            .ToList();
    }

    static string? FormatTaskState(short? state) => state switch
    {
        (short)TaskStateEnum.Waiting => "waiting",
        (short)TaskStateEnum.Reading => "reading",
        (short)TaskStateEnum.Completed => "completed",
        (short)TaskStateEnum.Withdrawed => "withdrawed",
        (short)TaskStateEnum.SendBacked => "sendBacked",
        null => null,
        _ => state.Value.ToString()
    };

    static int? ReadIntArg(ScenarioStep step, string name)
    {
        if (step.Args is null || !step.Args.TryGetValue(name, out var el))
            return null;
        if (el.ValueKind == System.Text.Json.JsonValueKind.Number && el.TryGetInt32(out var n))
            return n;
        if (el.ValueKind == System.Text.Json.JsonValueKind.String
            && int.TryParse(el.GetString(), out var parsed))
            return parsed;
        return null;
    }
}
