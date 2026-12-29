using System;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.storage;
using sailflow.utils;
using sailflow.events;
using sailflow.hooks;
using sailflow.result;

namespace sailflow.run;

public static partial class FissionRuntime
{
    internal static void PrepareChild(SailClient sail, SQLBuilder kit, ActivityInstanceEntity shell, FlowCommandContext child)
    {
        if (string.IsNullOrEmpty(shell.FissionCohortId)) return;
        var c = ReloadCohort(sail, kit, shell.FissionCohortId);
        var policy = LoadPolicy(sail, kit, c.ProcessInstanceId);
        child.FissionItems = ListCohortItems(sail, kit, c).Where(i => !IsTerminal(i.State))
            .Select(i => new FissionItemInput { ItemBizPK = i.ItemBizPK, Title = i.Title, ItemBizCode = i.ItemBizCode }).ToList();
        child.FissionJoinPolicy = policy.JoinPolicy;
        child.FissionThreshold = policy.Threshold;
        child.FissionThresholdRemainder = policy.ThresholdRemainder;
        child.FissionLateItemArrival = policy.LateItemArrival;
        child.FissionReturnFuse = policy.ReturnFuse;
        child.FissionFuseSameActivity = policy.FuseSameActivity;
        child.FissionMaxItems = Limit(sail, kit, c.ProcessInstanceId, "Items", MaxItems);
        child.FissionMaxLiveCohorts = Limit(sail, kit, c.ProcessInstanceId, "Live", MaxLiveCohorts);
        child.FissionMaxGeneration = Limit(sail, kit, c.ProcessInstanceId, "Generation", MaxGeneration);
        c.ActivityInstanceId = shell.ActivityInstanceId;
        sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, c);
    }

    internal static void ReturnFromChild(SailClient sail, SQLBuilder kit, FlowCommandContext context, ProcessInstanceEntity child)
    {
        var shell = sail.ManagerFactory.Activities.GetById(kit, child.InvokedActInstanceId);
        if (string.IsNullOrEmpty(shell?.FissionCohortId)) return;
        var store = sail.Storages.GetRequired<IFissionCohortStorage>();
        store.LockBatch(kit, shell.ProcessInstanceId, sail.Clock.Now);
        var c = ReloadCohort(sail, kit, shell.FissionCohortId);
        context.CohortId = c.FissionCohortId;
        var rows = sail.Storages.GetRequired<IFissionItemStorage>().ListByProcessInstance(kit,
            child.ProcessInstanceId, ResolveBatchTable(sail, kit, child.ProcessId, child.ProcessInstanceId));
        var rejected = rows.Where(i => Same(i.State, StateRejected)).Select(i => i.ItemBizPK)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (rejected.Count == 0) return;
        var removed = ListCohortItems(sail, kit, c).Where(i => rejected.Contains(i.ItemBizPK)).ToList();
        ApplyRejectItems(sail, kit, context, c, removed);
        FireItems(sail, kit, context, shell, c, "Reject", Describe(removed, "Reject", c));
        RefreshCount(sail, kit, c);
    }

    // 子实例全驳回不经过 End，沿调用链同步结论。普通终止、取消和作废不进入此路径。
    internal static void PropagateRejectedChild(SailClient sail, SQLBuilder kit, ProcessInstanceEntity child, FlowCommandContext source)
    {
        if (string.IsNullOrEmpty(child.InvokedActInstanceId)) return;
        var shell = sail.ManagerFactory.Activities.GetById(kit, child.InvokedActInstanceId);
        if (string.IsNullOrEmpty(shell?.FissionCohortId)) return;
        var rows = sail.Storages.GetRequired<IFissionItemStorage>().ListByProcessInstance(kit,
            child.ProcessInstanceId, ResolveBatchTable(sail, kit, child.ProcessId, child.ProcessInstanceId));
        if (rows.Count == 0 || !rows.All(i => Same(i.State, StateRejected))) return;

        var parent = sail.ProcessInstances.GetById(kit, shell.ProcessInstanceId);
        var ctx = CloneCommand(source, shell, shell.FissionCohortId);
        ctx.TaskId = null;
        ctx.ProcessId = parent.ProcessId;
        ctx.Version = parent.Version;
        ctx.BizPK = parent.BizPK;
        ctx.BizChannel = parent.BizChannel;
        ReturnFromChild(sail, kit, ctx, child);
        var c = ReloadCohort(sail, kit, shell.FissionCohortId);
        if (c.ItemCount != 0) throw new WorkflowException("子流程全驳回后父群仍有未匹配明细。");
        CloseCohort(sail, kit, c, CohortRejected, shell);
        if (!string.IsNullOrEmpty(c.BranchId))
        {
            shell.ActivityState = (short)ActivityStateEnum.Completed;
            ContinueHeldActivity(sail, kit, shell, ctx);
            return;
        }
        var id = parent.ProcessInstanceId;
        if (LiveCountOf(ScopeItems(sail, kit, c)) == 0)
        {
            sail.ProcessInstances.Terminate(kit, parent, ctx);
            ClosePack(sail, kit, id);
            var hook = FlowCapabilityPipeline.BuildHookContext(sail, kit, ctx, id, shell, null,
                EventFireTypeEnum.OnProcessTerminated, FlowOperation.Terminate);
            FlowCapabilityPipeline.AfterSuccess(sail, kit, hook, EventFireTypeEnum.OnProcessTerminated);
            PropagateRejectedChild(sail, kit, parent, ctx);
            return;
        }
        var result = WfExecutedResult.Default();
        TryReleaseJoin(sail, kit, ctx, id, result);
        CompleteAfterLastReject(sail, kit, ctx, id, result);
    }

    // 已到 End 的波次不再触发结束节点。补办结时也要沿用子流程正常返回路径。
    static void CompleteAfterLastReject(SailClient sail, SQLBuilder kit, FlowCommandContext ctx,
        string id, WfExecutedResult result)
    {
        var groups = sail.Storages.GetRequired<IFissionCohortStorage>().ListByProcessInstance(kit, id);
        if (groups.Any(g => Same(g.State, CohortLive) || Same(g.State, "Parallel"))) return;
        var pi = sail.ProcessInstances.GetById(kit, id);
        if (pi.ProcessState == (short)ProcessStateEnum.Running)
        {
            pi = sail.ProcessInstances.Complete(kit, id, ctx);
            if (sail.ProcessInstances.IsSubProcess(pi))
                NodeMediatorEnd.ContinueMainProcessRunning(sail, pi, kit);
        }
        StampFinishOutcome(sail, kit, id, result);
    }

    internal static void BindNextParentTask(SailClient sail, SQLBuilder kit, FlowCommandContext context)
    {
        if (string.IsNullOrEmpty(context.CohortId)) return;
        var c = ReloadCohort(sail, kit, context.CohortId);
        if (Same(c.State, CohortLive)) AttachOpenWorkItems(sail, kit, c);
    }
}
