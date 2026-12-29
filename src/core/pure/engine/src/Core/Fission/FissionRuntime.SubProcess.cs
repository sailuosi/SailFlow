using System;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.storage;
using sailflow.utils;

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
        RefreshCount(sail, kit, c);
    }

    internal static void BindNextParentTask(SailClient sail, SQLBuilder kit, FlowCommandContext context)
    {
        if (string.IsNullOrEmpty(context.CohortId)) return;
        var c = ReloadCohort(sail, kit, context.CohortId);
        if (Same(c.State, CohortLive)) AttachOpenWorkItems(sail, kit, c);
    }
}
