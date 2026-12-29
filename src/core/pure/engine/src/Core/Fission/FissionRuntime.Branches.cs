using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.storage;
using sailflow.utils;
using sailflow.lanes;

using sailflow.result;

namespace sailflow.run;

public static partial class FissionRuntime
{
    // 职能支路只保存当前成员与命运。原始业务行在整个职能并行段内仍归并行父群。
    sealed class BranchMember
    {
        public BranchMember() { }
        public string Group { get; set; }
        public string State { get; set; }
        public int? Generation { get; set; }
        public byte? Frozen { get; set; }
    }

    static string BranchKey(string id) => "sail.fissionBranch." + id.ToUpperInvariant();
    static Dictionary<string, BranchMember> ReadBranch(SailClient sail, SQLBuilder kit, FissionCohortEntity c)
    {
        var json = GetVar(sail, kit, c.ProcessInstanceId, BranchKey(c.BranchId));
        if (string.IsNullOrEmpty(json)) throw new WorkflowException("缺少职能支路明细。");
        return new Dictionary<string, BranchMember>(JsonSerializer.Deserialize<Dictionary<string, BranchMember>>(json),
            StringComparer.OrdinalIgnoreCase);
    }

    static IList<FissionItemEntity> ScopeItems(SailClient sail, SQLBuilder kit, FissionCohortEntity c)
    {
        var rows = sail.Storages.GetRequired<IFissionItemStorage>().ListByProcessInstance(kit,
            c.ProcessInstanceId, ResolveBatchTable(sail, kit, c.ProcessId, c.ProcessInstanceId));
        if (string.IsNullOrEmpty(c.BranchId)) return rows;
        var membership = ReadBranch(sail, kit, c);
        var items = rows.Where(i => membership.ContainsKey(i.FissionItemId)).ToList();
        foreach (var i in items)
        {
            var m = membership[i.FissionItemId];
            i.FissionCohortId = m.Group;
            i.Generation = m.Generation;
            i.State = m.State;
            i.Frozen = m.Frozen;
        }
        return items;
    }

    static void UpdateMember(SailClient sail, SQLBuilder kit, FissionCohortEntity c, FissionItemEntity item, string table)
    {
        if (string.IsNullOrEmpty(c.BranchId))
        {
            sail.Storages.GetRequired<IFissionItemStorage>().Update(kit, item, table);
            return;
        }
        var members = ReadBranch(sail, kit, c);
        var m = members[item.FissionItemId];
        m.Group = item.FissionCohortId;
        m.State = item.State;
        m.Generation = item.Generation;
        m.Frozen = item.Frozen;
        SaveVar(sail, kit, sail.ManagerFactory.ProcessInstances.GetById(kit, c.ProcessInstanceId),
            BranchKey(c.BranchId), JsonSerializer.Serialize(members));
    }

    internal static void StartBranch(SailClient sail, SQLBuilder kit, ProcessInstanceEntity pi,
        ActivityInstanceEntity gateway, ActivityInstanceEntity ai)
    {
        if (string.IsNullOrEmpty(gateway.FissionCohortId)) return;
        var parent = ReloadCohort(sail, kit, gateway.FissionCohortId);
        if (parent == null) return;
        if (CountLiveCohorts(sail, kit, pi.ProcessInstanceId) >= Limit(sail, kit, pi.ProcessInstanceId, "Live", MaxLiveCohorts)
            && parent.State == "Parallel") throw new WorkflowException("职能支路超出裂变活群上限。");
        var store = sail.Storages.GetRequired<IFissionCohortStorage>();
        var items = ListCohortItems(sail, kit, parent).Where(x => !IsTerminal(x.State)).ToList();
        parent.State = "Parallel";
        store.Update(kit, parent);
        var branch = CreateChildCohort(sail, kit, parent, new FissionGroup { Items = items, Verb = "Approve" }, sail.Clock.Now);
        branch.BranchId = branch.FissionCohortId;
        branch.ActivityInstanceId = ai.ActivityInstanceId;
        branch.Generation = parent.Generation;
        store.Update(kit, branch);
        ai.FissionCohortId = branch.FissionCohortId;
        sail.Storages.GetRequired<IActivityInstanceStorage>().Update(kit, ai);
        var members = items.ToDictionary(i => i.FissionItemId, i => new BranchMember
            { Group = branch.FissionCohortId, State = StateInPack, Frozen = 0, Generation = i.Generation });
        SaveVar(sail, kit, pi, BranchKey(branch.BranchId), JsonSerializer.Serialize(members));
    }

    internal static void BindGatewayExit(SailClient sail, SQLBuilder kit, ActivityInstanceEntity ai)
    {
        if (string.IsNullOrEmpty(ai.FissionCohortId)) return;
        var c = ReloadCohort(sail, kit, ai.FissionCohortId);
        if (c == null || !Same(c.State, CohortLive)) return;
        c.ActivityInstanceId = ai.ActivityInstanceId;
        sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, c);
    }

    internal static bool ReachGateway(SailClient sail, SQLBuilder kit, ActivityInstanceEntity from,
        ActivityInstanceEntity gateway, bool joining, bool departed, FlowCommandContext context)
    {
        if (string.IsNullOrEmpty(from.FissionCohortId)) return true;
        var origin = ReloadCohort(sail, kit, from.FissionCohortId);
        if (origin == null) return true;
        var store = sail.Storages.GetRequired<IFissionCohortStorage>();
        if (joining && !string.IsNullOrEmpty(origin.BranchId))
        {
            origin.State = CohortJoined;
            origin.JoinHold = 0;
            store.Update(kit, origin);
            // AndJoin 等待时也会返回 Successed，只有网关实际完成才允许回写父行。
            // 显式清兄弟后没有剩余令牌可到达，全支驳回仍需收口。
            var cleared = context?.ControlParameterSheet?.IsCancellingBrothersNode == 1
                && LiveCountOf(ScopeItems(sail, kit, origin)) == 0;
            if (!departed || (gateway?.ActivityState != (short)ActivityStateEnum.Completed && !cleared))
                return false;
            var root = ReloadCohort(sail, kit, origin.BranchId);
            var parent = ReloadCohort(sail, kit, root.ParentId);
            var branches = store.ListByProcessInstance(kit, parent.ProcessInstanceId)
                .Where(c => Same(c.ParentId, parent.FissionCohortId) && Same(c.BranchId, c.FissionCohortId)).ToList();
            var rejected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var branch in branches)
                foreach (var entry in ReadBranch(sail, kit, branch))
                    if (Same(entry.Value.State, StateRejected)) rejected.Add(entry.Key);
            var table = ResolveBatchTable(sail, kit, parent.ProcessId, parent.ProcessInstanceId);
            foreach (var item in ListCohortItems(sail, kit, parent))
            {
                item.State = rejected.Contains(item.FissionItemId) ? StateRejected : StateInPack;
                item.Frozen = (byte)(Same(item.State, StateRejected) ? 1 : 0);
                UpdateMember(sail, kit, parent, item, table);
            }
            parent.State = CohortLive;
            parent.JoinHold = 0;
            parent.ActivityInstanceId = gateway.ActivityInstanceId;
            RefreshCount(sail, kit, parent);
            if (parent.ItemCount == 0 && string.IsNullOrEmpty(parent.BranchId)
                && LiveCountOf(ScopeItems(sail, kit, parent)) == 0)
            {
                parent.State = CohortRejected;
                store.Update(kit, parent);
                // 最后一支刚完成投票，沿用离开否决的同实例、已办本人校验。
                var veto = CloneCommand(context, from, parent.FissionCohortId);
                veto.LeaveVetoNested = true;
                var result = new TerminateLane(sail, kit, veto).Execute();
                if (result.Status != WfExecutedStatus.Success)
                    throw new WorkflowException(result.Message ?? "职能汇合驳回失败。");
                return false;
            }
            origin = parent;
        }
        if (departed && gateway != null)
        {
            gateway.FissionCohortId = origin.FissionCohortId;
            sail.Storages.GetRequired<IActivityInstanceStorage>().Update(kit, gateway);
        }
        return true;
    }
}
