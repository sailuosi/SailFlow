using System;
using System.Collections.Generic;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.events;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.lanes;
using sailflow.result;
using sailflow.storage;
using sailflow.utils;

namespace sailflow.run
{
    /// <summary>
    /// 裂变内核：发起纳入、混合结论拆群、汇聚策略、回归熔合与终态收口。
    /// 全部在当前办理 kit 内执行。
    /// </summary>
    public static partial class FissionRuntime
    {
        public const int MaxItems = 200;
        public const int MaxLiveCohorts = 32;
        public const int MaxGeneration = 8;

        public const string StateInPack = "InPack";
        public const string StateReturned = "Returned";
        public const string StatePassedHold = "PassedHold";
        public const string StateReleased = "Released";
        public const string StateRejected = "Rejected";
        public const string StateCancelled = "Cancelled";

        public const string CohortLive = "Live";
        public const string CohortJoined = "Joined";
        public const string CohortRejected = "Rejected";
        public const string CohortCancelled = "Cancelled";

        public const string DirForward = "Forward";
        public const string DirBackward = "Backward";
        public const string DirHold = "Hold";

        public const string FinishPartial = "Partial";
        public const string FinishOutcomeVar = "sail.fissionFinish";

        public const string PolicyWaitAll = "WaitAll";
        public const string PolicyPartialRelease = "PartialRelease";
        public const string PolicyThreshold = "Threshold";
        public const string LateCatchUpThenReenter = "CatchUpThenReenter";
        public const string LateReenter = "Reenter";
        public const string LateReject = "Reject";
        public const string RemainderWait = "Wait";
        public const string RemainderPartialRelease = "PartialRelease";
        public const string ReturnFuseAuto = "Auto";
        public const string ReturnFuseNever = "Never";
        public const string ReturnFuseRejectIfGone = "RejectIfGone";

        public const string VarJoinPolicy = "sail.fissionJoinPolicy";
        public const string VarThreshold = "sail.fissionThreshold";
        public const string VarLateItemArrival = "sail.fissionLateItemArrival";
        public const string VarThresholdRemainder = "sail.fissionThresholdRemainder";
        public const string VarReturnFuse = "sail.fissionReturnFuse";
        public const string VarFuseSameActivity = "sail.fissionFuseSameActivity";
        public const string VarJoinReleased = "sail.fissionJoinReleased";

        /// <summary>驳回 / 作废明细不再计入存活集。</summary>
        public static bool IsTerminalState(string state)
            => string.Equals(state, StateRejected, StringComparison.OrdinalIgnoreCase)
               || string.Equals(state, StateCancelled, StringComparison.OrdinalIgnoreCase);

        /// <summary>本岗已通过冻结：再审时不再点名，也不参与拆群。</summary>
        public static bool IsFrozenItem(FissionItemEntity item)
            => item != null
               && item.Frozen == 1
               && string.Equals(item.State, StatePassedHold, StringComparison.OrdinalIgnoreCase);

        /// <summary>存活明细数：非终态。</summary>
        public static int LiveCountOf(IEnumerable<FissionItemEntity> items)
            => items == null ? 0 : items.Count(x => x != null && !IsTerminalState(x.State));

        /// <summary>汇聚分母：存活明细。</summary>
        public static int JoinLiveCountOf(IEnumerable<FissionItemEntity> items)
            => LiveCountOf(items);

        /// <summary>已到汇聚的明细数。</summary>
        public static int ArrivedCountOf(IEnumerable<FissionItemEntity> items)
            => items == null
                ? 0
                : items.Count(x => x != null && string.Equals(x.State, StatePassedHold, StringComparison.OrdinalIgnoreCase));

        /// <summary>解析 Threshold 单串。空=全到齐；<c>%</c> 为比例；否则为数量。</summary>
        public static bool TryParseThreshold(string raw, out bool isRate, out double value, out bool isFull)
        {
            isRate = true;
            value = 1;
            isFull = true;
            if (string.IsNullOrWhiteSpace(raw))
                return true;
            var s = raw.Trim();
            if (s.EndsWith('%'))
            {
                if (!double.TryParse(s[..^1].Trim(), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out var pct))
                    return false;
                isRate = true;
                if (!(pct > 0 && pct <= 100)) return false;
                value = pct / 100.0;
                isFull = pct >= 100.0;
                return true;
            }
            if (!double.TryParse(s, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var count))
                return false;
            isRate = false;
            if (!(count > 0 && count <= int.MaxValue && Math.Truncate(count) == count)) return false;
            value = count;
            isFull = false;
            return true;
        }

        /// <summary>到达数是否达到门槛。</summary>
        public static bool ThresholdSatisfied(string raw, int arrived, int live)
        {
            if (!TryParseThreshold(raw, out var isRate, out var value, out var isFull) || isFull)
                return live > 0 && arrived >= live;
            if (isRate)
                return live > 0 && (double)arrived / live >= value;
            return live > 0 && arrived >= Math.Min(value, live);
        }

        /// <summary>当前到达是否允许放行。</summary>
        public static bool IsJoinReleasable(
            string policy,
            string threshold,
            string remainder,
            bool joinReleased,
            int arrived,
            int live)
        {
            if (live <= 0)
                return false;
            if (string.Equals(policy, PolicyPartialRelease, StringComparison.OrdinalIgnoreCase))
                return arrived > 0;
            if (string.Equals(policy, PolicyThreshold, StringComparison.OrdinalIgnoreCase))
            {
                if (joinReleased)
                {
                    if (string.Equals(remainder, RemainderWait, StringComparison.OrdinalIgnoreCase))
                        return arrived >= live;
                    return arrived > 0;
                }
                return ThresholdSatisfied(threshold, arrived, live);
            }
            return arrived >= live;
        }

        /// <summary>回归熔合：同活动且主群仍打开或停在汇聚。</summary>
        public static bool CanAutoFuse(string returningActivityId, string peerActivityId, bool peerOpenOrHold)
        {
            if (string.IsNullOrWhiteSpace(returningActivityId) || string.IsNullOrWhiteSpace(peerActivityId))
                return false;
            return peerOpenOrHold
                   && string.Equals(returningActivityId, peerActivityId, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Start 前校验明细袋。</summary>
        public static bool TryValidateStart(FlowCommandContext context, WfExecutedResult result)
        {
            var items = context?.FissionItems;
            var count = items?.Count ?? 0;
            if (context?.FissionEnabled == false && count > 0)
                return Reject(result, FissionReasonCodes.FissionNotEnabled, "流程未启用明细裂变。");
            if (context?.FissionRequired == true && count == 0)
                return Reject(result, FissionReasonCodes.FissionItemsRequired, "裂变流程必须纳入明细列表。");
            if (count == 0)
                return true;
            if (context.FissionMaxItems <= 0 || context.FissionMaxLiveCohorts <= 0 || context.FissionMaxGeneration < 0)
                return Reject(result, FissionReasonCodes.FissionLimitExceeded, "裂变上限配置无效。");
            if (Same(context.FissionJoinPolicy, PolicyThreshold) && !TryParseThreshold(context.FissionThreshold, out _, out _, out _))
                return Reject(result, "FissionInvalidThreshold", "阈值必须为正整数或 0 至 100% 之间的正百分比。");
            if (count > (context.FissionMaxItems ?? MaxItems))
                return Reject(result, FissionReasonCodes.FissionLimitExceeded, "单批明细超过上限 " + (context.FissionMaxItems ?? MaxItems) + "。");
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in items!)
            {
                var pk = item?.ItemBizPK?.Trim();
                if (string.IsNullOrWhiteSpace(pk))
                    return Reject(result, FissionReasonCodes.FissionItemBizPkInvalid, "明细 ItemBizPK 不能为空。");
                if (!seen.Add(pk))
                    return Reject(result, FissionReasonCodes.FissionItemBizPkInvalid, "明细 ItemBizPK 重复：" + pk);
            }
            return true;
        }

        /// <summary>Start 成功后写根群与明细，并挂到首个人工岗 AI。</summary>
        public static void BindStart(SailClient sail, SQLBuilder kit, FlowCommandContext context, WfExecutedResult result)
        {
            if (sail == null || kit == null || context == null || result == null)
                return;
            if (result.Status != WfExecutedStatus.Success)
                return;
            var items = context.FissionItems;
            if (items == null || items.Count == 0)
                return;

            var piId = result.ProcessInstanceIdStarted;
            if (string.IsNullOrWhiteSpace(piId))
                throw new WorkflowException("裂变发起缺少 ProcessInstanceId。");

            var pi = sail.ManagerFactory.ProcessInstances.GetById(kit, piId);
            if (pi == null)
                throw new WorkflowException("裂变发起后找不到流程实例。");

            var now = sail.Clock.Now;
            var cohortStore = sail.Storages.GetRequired<IFissionCohortStorage>();
            var itemStore = sail.Storages.GetRequired<IFissionItemStorage>();
            var itemTable = ResolveItemTable(sail, pi.ProcessId);

            var firstAi = FindFirstWorkItemAi(sail, kit, piId);
            if (!string.IsNullOrEmpty(firstAi?.MainActInstanceId))
                firstAi = sail.ManagerFactory.Activities.GetById(kit, firstAi.MainActInstanceId) ?? firstAi;
            var cohort = new FissionCohortEntity
            {
                ProcessInstanceId = piId,
                ProcessId = pi.ProcessId,
                ActivityInstanceId = firstAi?.ActivityInstanceId,
                Direction = DirForward,
                State = CohortLive,
                ItemCount = items.Count,
                Generation = 0,
                JoinHold = 0,
                CreatedDateTime = now,
                UpdatedDateTime = now
            };
            cohortStore.Insert(kit, cohort);

            foreach (var input in items)
            {
                itemStore.Insert(kit, new FissionItemEntity
                {
                    ProcessInstanceId = piId,
                    ProcessId = pi.ProcessId,
                    ItemBizPK = input.ItemBizPK.Trim(),
                    ItemBizCode = input.ItemBizCode,
                    Title = input.Title,
                    FissionCohortId = cohort.FissionCohortId,
                    State = StateInPack,
                    Frozen = 0,
                    Generation = 0,
                    CreatedDateTime = now,
                    UpdatedDateTime = now
                }, itemTable);
            }

            if (firstAi != null)
            {
                foreach (var seat in sail.ManagerFactory.Activities.GetActivityMulitipleInstanceWithState(
                    kit, firstAi.ActivityInstanceId, piId, null))
                {
                    seat.FissionCohortId = cohort.FissionCohortId;
                    sail.Storages.GetRequired<IActivityInstanceStorage>().Update(kit, seat);
                }
                firstAi.FissionCohortId = cohort.FissionCohortId;
                sail.Storages.GetRequired<IActivityInstanceStorage>().Update(kit, firstAi);
            }

            SnapshotPolicy(sail, kit, pi, context);
        }

        /// <summary>办理前：未启用却带混合结论则拒绝；启用则校验归属。</summary>
        public static bool TryGateHandle(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            ActivityInstanceEntity ai,
            WfExecutedResult result)
        {
            if (context?.FissionSplitNested == true)
                return true;
            var decisions = context?.ItemDecisions;
            var hasDecisions = decisions != null && decisions.Count > 0;
            var piId = ai?.ProcessInstanceId ?? context?.ProcessInstanceId;
            var enabled = IsFissionInstance(sail, kit, piId);
            if (!enabled)
            {
                if (!string.IsNullOrWhiteSpace(ai?.FissionCohortId))
                    return Reject(result, "FissionPackUnavailable", "裂变批次明细不可用，禁止按普通流程办理。");
                if (hasDecisions || !string.IsNullOrWhiteSpace(context?.CohortId))
                    return Reject(result, FissionReasonCodes.FissionNotEnabled, "未启用裂变，不能提交群或明细结论。");
                return true;
            }

            sail.Storages.GetRequired<IFissionCohortStorage>().LockBatch(kit, piId, sail.Clock.Now);
            var cohort = ResolveCohort(sail, kit, ai, context);
            if (context?.LeaveVetoNested != true && !string.IsNullOrEmpty(context?.TaskId)
                && !HandleCommandGuard.TryRequireOpenTask(sail, sail.ManagerFactory.Tasks.GetTaskView(kit, context.TaskId), result))
                return false;
            if (cohort == null || !string.Equals(cohort.State, CohortLive, StringComparison.OrdinalIgnoreCase))
                return Reject(result, FissionReasonCodes.FissionItemNotInCohort, "当前待办没有存活裂变群。");

            if (ai == null || !Same(cohort.ProcessInstanceId, ai.ProcessInstanceId)
                || !OwnsActivity(sail, kit, cohort, ai)
                || (!string.IsNullOrWhiteSpace(ai.FissionCohortId) && !Same(ai.FissionCohortId, cohort.FissionCohortId))
                || (!string.IsNullOrWhiteSpace(context?.ProcessInstanceId) && !Same(context.ProcessInstanceId, ai.ProcessInstanceId)))
                return Reject(result, FissionReasonCodes.FissionItemNotInCohort, "群与当前实例或活动不一致。");
            context!.CohortId = cohort.FissionCohortId;
            var pi = sail.ManagerFactory.ProcessInstances.GetById(kit, piId);
            var processModel = sail.ProcessModelFactory.CreateByProcessInstance(kit, pi);
            var node = processModel?.GetActivity(ai.ActivityId);
            context.FissionNodeAllowed = node?.FissionEnabled != false;
            var unnamed = !string.IsNullOrWhiteSpace(node?.UnnamedDefault)
                ? node.UnnamedDefault
                : processModel?.Process?.UnnamedDefault;
            context.FissionUnnamedApprove = Same(unnamed, "Approve");
            if (!hasDecisions)
                return true;

            var members = ListCohortItems(sail, kit, cohort);
            var byId = members.ToDictionary(x => x.FissionItemId, StringComparer.OrdinalIgnoreCase);
            var byPk = members
                .Where(x => !string.IsNullOrWhiteSpace(x.ItemBizPK))
                .ToDictionary(x => x.ItemBizPK, StringComparer.OrdinalIgnoreCase);

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in decisions!)
            {
                if (d == null || string.IsNullOrWhiteSpace(d.Verb) || NormalizeVerb(d.Verb, "") == "")
                    return Reject(result, "FissionInvalidDecision", "请指定有效的明细结论。");
                var item = ResolveDecisionItem(d, byId, byPk);
                if (item == null || !IsHandleable(item) || !Same(item.ProcessInstanceId, piId)
                    || (!string.IsNullOrWhiteSpace(d.ItemId) && !Same(item.FissionItemId, d.ItemId))
                    || (!string.IsNullOrWhiteSpace(d.ItemBizPK) && !Same(item.ItemBizPK, d.ItemBizPK))
                    || !seen.Add(item.FissionItemId))
                    return Reject(result, FissionReasonCodes.FissionItemNotInCohort, "明细不属于本群或已终态。");
                d.ItemId = item.FissionItemId;
            }
            return true;
        }

        /// <summary>混合结论或 Hold 残留则同事务拆群并分别办理。已处理返回 true。</summary>
        public static bool TrySplitAndHandle(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            ActivityInstanceEntity ai,
            string defaultVerb,
            WfExecutedResult result)
        {
            if (context?.FissionSplitNested == true)
                return false;
            if (!IsFissionInstance(sail, kit, ai?.ProcessInstanceId ?? context?.ProcessInstanceId))
                return false;

            var cohort = ResolveCohort(sail, kit, ai, context);
            if (cohort == null)
                return false;

            var members = ListCohortItems(sail, kit, cohort)
                .Where(x => IsHandleable(x))
                .ToList();
            if (members.Count == 0)
            {
                Reject(result, "FissionFrozen", "当前群没有可办理明细。");
                return true;
            }
            var plan = BuildPlan(members, context?.ItemDecisions, defaultVerb, context);
            var frozen = ListCohortItems(sail, kit, cohort).Where(IsFrozenItem).ToList();
            if (frozen.Count > 0 && (plan.NeedsSplit || !Same(defaultVerb, "Approve")))
            {
                if (plan.Groups.All(g => Same(g.Verb, "Hold")))
                {
                    Reject(result, "FissionDecisionConflict", "全部可办明细暂不处理，请保留待办。");
                    return true;
                }
                plan.Groups.Add(new FissionGroup { Verb = "Frozen", Items = frozen });
                plan.NeedsSplit = true;
            }
            if (!plan.NeedsSplit)
            {
                var only = plan.Groups.Single();
                if (!Same(only.Verb, defaultVerb))
                {
                    Reject(result, "FissionDecisionConflict", Same(only.Verb, "Hold")
                        ? "全部明细暂不处理，请保留待办。" : "明细结论与办理按钮不一致。");
                    return true;
                }
                if (Same(defaultVerb, "SendBack") && !string.IsNullOrWhiteSpace(only.SendBackTargetActivityId)
                    && context.NextActivityPerformers?.Count > 0
                    && !context.NextActivityPerformers.Keys.Any(k => Same(k, only.SendBackTargetActivityId)))
                {
                    Reject(result, "FissionDecisionConflict", "明细退回落点与整群落点不一致。");
                    return true;
                }
                WriteDecisions(sail, kit, context, cohort, plan.Named, defaultVerb);
                FireItems(sail, kit, context, ai, cohort, only.Verb, Describe(members, only.Verb, cohort, plan.Named));
                return false;
            }

            if (!context.FissionNodeAllowed)
            {
                Reject(result, FissionReasonCodes.FissionNotEnabled, "当前节点只允许整群办理。");
                return true;
            }
            if ((cohort.Generation ?? 0) >= Limit(sail, kit, cohort.ProcessInstanceId, "Generation", MaxGeneration))
            {
                Reject(result, FissionReasonCodes.FissionLimitExceeded, "裂变世代超过上限。");
                return true;
            }

            var liveCount = CountLiveCohorts(sail, kit, cohort.ProcessInstanceId);
            if (liveCount + plan.Groups.Count(g => !Same(g.Verb, "Reject")) - 1 > Limit(sail, kit, cohort.ProcessInstanceId, "Live", MaxLiveCohorts))
            {
                Reject(result, FissionReasonCodes.FissionLimitExceeded, "同时存活群超过上限。");
                return true;
            }

            if (HasPendingHostWork(sail, kit, ai, cohort))
            {
                Reject(result, "FissionDecisionConflict", "会签或票签尚未离开，不能按明细拆群。");
                return true;
            }

            ExecuteSplit(sail, kit, context, ai!, cohort, plan, result);
            return true;
        }

        /// <summary>整群通过后：WaitAll 可能停住；到齐则放行；办结写 Partial。</summary>
        public static void AfterUniformApprove(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            ActivityInstanceEntity ai,
            WfExecutedResult result)
        {
            if (result?.Status != WfExecutedStatus.Success)
                return;
            if (!IsFissionInstance(sail, kit, ai?.ProcessInstanceId))
                return;
            var cohort = ResolveCohort(sail, kit, ai, context);
            if (cohort == null)
                return;

            if (context.FissionAwaitLeave || !Same(cohort.State, CohortLive))
            {
                StampFinishOutcome(sail, kit, cohort.ProcessInstanceId, result);
                return;
            }
            if (!string.IsNullOrEmpty(ai?.MainActInstanceId))
                ai = sail.ManagerFactory.Activities.GetById(kit, cohort.ActivityInstanceId) ?? ai;
            AttachOpenWorkItems(sail, kit, cohort);
            if (context?.FissionHoldContinue == true)
            {
                var next = NextStepUtility.SerializeNextStepPerformers(context.NextActivityPerformers, sail.JsonSerializer);
                if (!string.IsNullOrEmpty(next))
                    sail.ManagerFactory.Activities.Update(kit, new ActivityInstanceEntity
                        { ActivityInstanceId = ai.ActivityInstanceId, NextStepPerformers = next });
                HoldCohort(sail, kit, cohort);
                if (ShouldHoldAfterApprove(sail, kit, cohort)
                    && !HasOpenWorkItem(sail, kit, cohort.ProcessInstanceId, ai?.ActivityId))
                    EnsureHoldToken(sail, kit, cohort, context);
            }
            else
            {
                MoveCohortForward(sail, kit, cohort, context, ai);
                if (!TryFuseAfterArrival(sail, kit, cohort, context, result))
                    throw new WorkflowException(result.Message ?? "裂变迟到明细被拒绝。");
            }

            TryReleaseJoin(sail, kit, context, cohort.ProcessInstanceId, result);
            StampFinishOutcome(sail, kit, cohort.ProcessInstanceId, result);
        }

        /// <summary>整群退回后改明细为 Returned，并把群挂到新落点 AI。</summary>
        public static void AfterSendBack(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            ActivityInstanceEntity fromAi,
            WfExecutedResult result)
        {
            if (result?.Status != WfExecutedStatus.Success)
                return;
            if (!IsFissionInstance(sail, kit, fromAi?.ProcessInstanceId))
                return;
            var cohort = ResolveCohort(sail, kit, fromAi, context);
            if (cohort == null)
                return;

            var now = sail.Clock.Now;
            var itemStore = sail.Storages.GetRequired<IFissionItemStorage>();
            var table = ResolveBatchTable(sail, kit, cohort.ProcessId, cohort.ProcessInstanceId);
            foreach (var item in ListCohortItems(sail, kit, cohort))
            {
                if (!IsHandleable(item))
                    continue;
                item.State = StateReturned;
                item.Frozen = 0;
                item.UpdatedDateTime = now;
                UpdateMember(sail, kit, cohort, item, table);
            }

            CancelSiblings(sail, kit, context, cohort);
            cohort.Direction = DirBackward;
            cohort.JoinHold = 0;
            cohort.BackSrcActInstanceId = fromAi?.ActivityInstanceId;
            cohort.UpdatedDateTime = now;
            var target = FindOpenAiForCohort(sail, kit, cohort) ?? FindNewestOpenWorkItem(sail, kit, cohort.ProcessInstanceId, unboundOnly: true);
            if (target != null)
            {
                cohort.ActivityInstanceId = target.ActivityInstanceId;
                target.FissionCohortId = cohort.FissionCohortId;
                sail.Storages.GetRequired<IActivityInstanceStorage>().Update(kit, target);
            }
            sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, cohort);
            TryReleaseJoin(sail, kit, context, cohort.ProcessInstanceId, result);
        }

        /// <summary>返送后尝试熔回原岗仍打开的主群。</summary>
        public static void AfterResend(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            ActivityInstanceEntity fromAi,
            WfExecutedResult result)
        {
            if (result?.Status != WfExecutedStatus.Success)
                return;
            if (!IsFissionInstance(sail, kit, fromAi?.ProcessInstanceId))
                return;
            var cohort = ResolveCohort(sail, kit, fromAi, context);
            if (cohort == null)
                return;

            var now = sail.Clock.Now;
            var itemStore = sail.Storages.GetRequired<IFissionItemStorage>();
            var table = ResolveBatchTable(sail, kit, cohort.ProcessId, cohort.ProcessInstanceId);
            foreach (var item in ListCohortItems(sail, kit, cohort))
            {
                if (IsTerminal(item.State))
                    continue;
                item.State = StateInPack;
                item.UpdatedDateTime = now;
                UpdateMember(sail, kit, cohort, item, table);
            }

            cohort.Direction = DirForward;
            cohort.UpdatedDateTime = now;
            var arrived = FindOpenAiForCohort(sail, kit, cohort) ??
                FindNewestOpenWorkItem(sail, kit, cohort.ProcessInstanceId, excludeAi: fromAi?.ActivityInstanceId, unboundOnly: true);
            if (arrived != null)
                cohort.ActivityInstanceId = arrived.ActivityInstanceId;
            sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, cohort);

            if (!TryFuseAfterArrival(sail, kit, cohort, context, result, isReturn: true))
                throw new WorkflowException(result.Message ?? "裂变回归熔合被拒绝。");
            AttachOpenWorkItems(sail, kit, ReloadCohort(sail, kit, cohort.FissionCohortId) ?? cohort);
        }

        /// <summary>整群跳转后重绑打开待办，并在到 End 时写 Partial。</summary>
        public static void AfterJump(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            ActivityInstanceEntity fromAi,
            WfExecutedResult result)
        {
            if (result?.Status != WfExecutedStatus.Success)
                return;
            if (!IsFissionInstance(sail, kit, fromAi?.ProcessInstanceId ?? context?.ProcessInstanceId))
                return;
            var cohort = ResolveCohort(sail, kit, fromAi, context);
            if (cohort != null && Same(cohort.State, CohortLive))
                AttachOpenWorkItems(sail, kit, cohort);
            StampFinishOutcome(sail, kit, fromAi?.ProcessInstanceId ?? context?.ProcessInstanceId, result);
        }

        /// <summary>部分驳回明细出列，全部驳回保留行结论并按 RejectModeTerminate 收口。</summary>
        public static bool TryPartialReject(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            ActivityInstanceEntity ai,
            WfExecutedResult result)
        {
            if (context?.FissionSplitNested == true)
                return false;
            if (!IsFissionInstance(sail, kit, ai?.ProcessInstanceId ?? context?.ProcessInstanceId))
                return false;
            var cohort = ResolveCohort(sail, kit, ai, context);
            if (cohort == null)
                return false;
            if (HasPendingHostWork(sail, kit, ai, cohort))
            {
                Reject(result, "FissionDecisionConflict", "会签或票签尚未离开，不能按明细拆群。");
                return true;
            }

            var members = ListCohortItems(sail, kit, cohort).Where(x => IsHandleable(x)).ToList();
            var plan = BuildPlan(members, context?.ItemDecisions, "Reject", context);
            var rejectIds = plan.Groups
                .Where(g => string.Equals(g.Verb, "Reject", StringComparison.OrdinalIgnoreCase))
                .SelectMany(g => g.Items)
                .Select(x => x.FissionItemId)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (rejectIds.Count == 0)
                rejectIds = members.Select(x => x.FissionItemId).ToHashSet(StringComparer.OrdinalIgnoreCase);

            CancelSiblings(sail, kit, context, cohort);
            var liveAfter = LiveCountOf(ScopeItems(sail, kit, cohort)) - rejectIds.Count;
            if (liveAfter <= 0)
            {
                ApplyRejectItems(sail, kit, context, cohort, members);
                cohort.State = CohortRejected;
                cohort.ItemCount = 0;
                sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, cohort);
                if (!string.IsNullOrEmpty(cohort.BranchId))
                {
                    // 支内驳回只提交本支结论，职能汇合后再决定批次终态。
                    CloseOpenTasks(sail, kit, ai, context);
                    sail.ManagerFactory.Activities.Complete(kit, ai.ActivityInstanceId, context);
                    ai.ActivityState = (short)ActivityStateEnum.Completed;
                    var arrival = CloneCommand(context, ai, cohort.FissionCohortId);
                    // Reject 的上一岗办理人不能用于选择汇合后的下一岗。
                    arrival.NextActivityPerformers = null;
                    ContinueHeldActivity(sail, kit, ai, arrival);
                    result.Status = WfExecutedStatus.Success;
                    return true;
                }
                var terminal = new TerminateLane(sail, kit, context).Execute();
                result.Status = terminal.Status;
                result.Message = terminal.Message;
                result.ReasonCode = RejectReasonCodes.RejectModeTerminate;
                return true;
            }

            ApplyRejectItems(sail, kit, context, cohort, members.Where(x => rejectIds.Contains(x.FissionItemId)).ToList());
            var remain = members.Where(x => !rejectIds.Contains(x.FissionItemId)).ToList();
            if (remain.Count == 0)
            {
                CloseCohort(sail, kit, cohort, CohortRejected, ai);
            }
            else
            {
                RefreshCount(sail, kit, cohort);
            }

            result.Status = WfExecutedStatus.Success;
            result.Message = "Fission partial reject.";
            TryReleaseJoin(sail, kit, context, cohort.ProcessInstanceId, result);
            // 先放行群可能已经到 End，最后一个回改群被驳回时不会再触发 End。
            if (string.IsNullOrEmpty(cohort.BranchId))
                CompleteAfterLastReject(sail, kit, context, cohort.ProcessInstanceId, result);
            return true;
        }

        /// <summary>通过后若策略仍要求等待，跳过 ContinueForward。</summary>
        public static bool ShouldHoldContinue(SailClient sail, SQLBuilder kit, ActivityInstanceEntity ai, FlowCommandContext context)
        {
            if (context?.FissionHoldContinue == true)
                return true;
            if (ai == null || string.IsNullOrWhiteSpace(ai.FissionCohortId))
                return false;
            var cohort = sail.Storages.GetRequired<IFissionCohortStorage>().GetById(kit, ai.FissionCohortId);
            return cohort != null && ShouldHoldAfterApprove(sail, kit, cohort);
        }

        /// <summary>到 End 时收本波明细。仍有未走完的存活明细时返回 false，推迟实例办结。</summary>
        public static bool TryCompleteAtEnd(
            SailClient sail,
            SQLBuilder kit,
            ActivityForwardContext forward,
            out ProcessInstanceEntity processInstance)
        {
            processInstance = null;
            var pi = forward?.ProcessInstance;
            var piId = pi?.ProcessInstanceId;
            if (sail == null || kit == null || string.IsNullOrWhiteSpace(piId))
                return true;

            if (!string.IsNullOrEmpty(forward.FromActivityInstance?.FissionCohortId) || IsFissionInstance(sail, kit, piId))
            {
                CloseArrivingCohort(sail, kit, forward.FromActivityInstance, forward.ActivityResource?.Context);
                if (HasOpenLiveCohort(sail, kit, piId))
                {
                    processInstance = sail.ManagerFactory.ProcessInstances.GetById(kit, piId);
                    return false;
                }
            }

            processInstance = sail.ProcessInstances.Complete(kit, piId, forward.ActivityResource?.Context);
            return true;
        }

        /// <summary>进度查询：存活 / 回改 / 放行 / 驳回，以及活群与世代上限。</summary>
        public static FissionPackProgress QueryPack(SailClient sail, SQLBuilder kit, string processInstanceId)
        {
            var progress = new FissionPackProgress
            {
                MaxLiveCohorts = MaxLiveCohorts,
                MaxGenerationLimit = MaxGeneration,
                JoinPolicy = PolicyWaitAll
            };
            if (sail == null || kit == null || string.IsNullOrWhiteSpace(processInstanceId))
                return progress;
            if (!IsFissionInstance(sail, kit, processInstanceId))
                return progress;

            var pi = sail.ManagerFactory.ProcessInstances.GetById(kit, processInstanceId);
            var items = sail.Storages.GetRequired<IFissionItemStorage>()
                .ListByProcessInstance(kit, processInstanceId, ResolveBatchTable(sail, kit, pi?.ProcessId, processInstanceId));
            var cohorts = sail.Storages.GetRequired<IFissionCohortStorage>().ListByProcessInstance(kit, processInstanceId);
            progress.MaxItems = Limit(sail, kit, processInstanceId, "Items", MaxItems);
            progress.MaxLiveCohorts = Limit(sail, kit, processInstanceId, "Live", MaxLiveCohorts);
            progress.MaxGenerationLimit = Limit(sail, kit, processInstanceId, "Generation", MaxGeneration);
            progress.LiveCount = LiveCountOf(items);
            progress.ArrivedCount = ArrivedCountOf(items);
            progress.ReleasedCount = items.Count(x => string.Equals(x.State, StateReleased, StringComparison.OrdinalIgnoreCase));
            progress.ReturnedCount = items.Count(x => string.Equals(x.State, StateReturned, StringComparison.OrdinalIgnoreCase));
            progress.RejectedCount = items.Count(x => string.Equals(x.State, StateRejected, StringComparison.OrdinalIgnoreCase));
            var piState = pi?.ProcessState;
            progress.FinishedCount = piState == (short)ProcessStateEnum.Completed
                ? progress.LiveCount
                : 0;
            progress.LiveCohortCount = cohorts.Count(c => string.Equals(c.State, CohortLive, StringComparison.OrdinalIgnoreCase));
            progress.MaxGeneration = cohorts.Count == 0 ? 0 : cohorts.Max(c => c.Generation ?? 0);
            progress.FinishOutcome = GetVar(sail, kit, processInstanceId, FinishOutcomeVar);
            progress.JoinPolicy = LoadPolicy(sail, kit, processInstanceId).JoinPolicy;
            return progress;
        }

        /// <summary>终止 / 作废 / 取消：活群取消，未终态明细 Cancelled。</summary>
        public static void ClosePack(SailClient sail, SQLBuilder kit, string processInstanceId)
        {
            if (!IsFissionInstance(sail, kit, processInstanceId))
                return;
            var now = sail.Clock.Now;
            var cohortStore = sail.Storages.GetRequired<IFissionCohortStorage>();
            var itemStore = sail.Storages.GetRequired<IFissionItemStorage>();
            var cohorts = cohortStore.ListByProcessInstance(kit, processInstanceId);
            var processId = cohorts.FirstOrDefault()?.ProcessId;
            var table = ResolveBatchTable(sail, kit, processId, processInstanceId);
            foreach (var cohort in cohorts)
            {
                if (!string.Equals(cohort.State, CohortLive, StringComparison.OrdinalIgnoreCase))
                    continue;
                cohort.State = CohortCancelled;
                cohort.UpdatedDateTime = now;
                cohortStore.Update(kit, cohort);
            }
            foreach (var item in itemStore.ListByProcessInstance(kit, processInstanceId, table))
            {
                if (IsTerminal(item.State))
                    continue;
                item.State = StateCancelled;
                item.UpdatedDateTime = now;
                itemStore.Update(kit, item, table);
            }
        }

        /// <summary>按批次实例定位裂变明细。</summary>
        public static bool IsFissionInstance(SailClient sail, SQLBuilder kit, string processInstanceId)
        {
            if (sail == null || kit == null || string.IsNullOrWhiteSpace(processInstanceId))
                return false;
            if (!sail.Storages.TryGet<IFissionItemStorage>(out var store) || store == null)
                return false;
            try
            {
                var pi = sail.ManagerFactory.ProcessInstances.GetById(kit, processInstanceId);
                var table = ResolveBatchTable(sail, kit, pi?.ProcessId, processInstanceId);
                return store.ListByProcessInstance(kit, processInstanceId, table).Count > 0;
            }
            catch
            {
                return false;
            }
        }

        static void CancelSiblings(SailClient sail, SQLBuilder kit, FlowCommandContext ctx, FissionCohortEntity current)
        {
            if (ctx.FissionSplitNested || ctx.ControlParameterSheet?.IsCancellingBrothersNode != 1) return;
            var store = sail.Storages.GetRequired<IFissionCohortStorage>();
            var groups = store.ListByProcessInstance(kit, current.ProcessInstanceId);
            var table = ResolveBatchTable(sail, kit, current.ProcessId, current.ProcessInstanceId);
            foreach (var sibling in groups.Where(c => Same(c.State, CohortLive)
                && !Same(c.FissionCohortId, current.FissionCohortId) && Same(c.ParentId, current.ParentId)))
            {
                var ai = sail.ManagerFactory.Activities.GetById(kit, sibling.ActivityInstanceId);
                if (ai != null && sail.ManagerFactory.Activities.IncludeRunningState(ai))
                {
                    sail.ManagerFactory.Tasks.CloseAllOpenTasksOnActivity(kit, ai, ctx);
                    sail.ManagerFactory.Activities.Cancel(kit, ai.ActivityInstanceId, ctx);
                }
                foreach (var item in ListCohortItems(sail, kit, sibling).Where(i => !IsTerminal(i.State)))
                {
                    item.State = StateCancelled;
                    item.UpdatedDateTime = sail.Clock.Now;
                    UpdateMember(sail, kit, sibling, item, table);
                }
                sibling.State = CohortCancelled;
                sibling.JoinHold = 0;
                sibling.ItemCount = 0;
                store.Update(kit, sibling);
            }
        }

        static void ExecuteSplit(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            ActivityInstanceEntity ai,
            FissionCohortEntity parent,
            FissionPlan plan,
            WfExecutedResult result)
        {
            if (plan.Groups.Any(g => Same(g.Verb, "Reject") || Same(g.Verb, "SendBack")))
                CancelSiblings(sail, kit, context, parent);
            var undo = CaptureSplit(sail, kit, parent);
            var before = QueryPack(sail, kit, parent.ProcessInstanceId);
            var changes = new List<FissionChange>();
            var now = sail.Clock.Now;
            parent.State = CohortJoined;
            parent.UpdatedDateTime = now;
            sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, parent);

            // 先关闭拆出活动，避免最后一组到 End 时终态收口再关闭一次。
            var retaining = plan.Groups.Any(g => Same(g.Verb, "Hold"));
            if (!retaining)
            {
                CloseOpenTasks(sail, kit, ai, context);
                sail.ManagerFactory.Activities.Complete(kit, ai.ActivityInstanceId, context);
            }
            // 先落 Hold / 退回 / 驳回，再通过：通过子群若先到 End，退回群尚未建出会把整包办结
            foreach (var group in plan.Groups.OrderBy(g => g.Verb == "Frozen" ? -1 : SplitVerbOrder(g.Verb)))
            {
                var child = CreateChildCohort(sail, kit, parent, group, now);
                undo.Children.Add(child.FissionCohortId);
                if (group.Verb != "Frozen")
                    WriteDecisions(sail, kit, context, parent, plan.Named, plan.DefaultVerb, group.Items, child.FissionCohortId);
                ReassignItems(sail, kit, child, group.Items, group.Verb, now);
                if (group.Verb == "Frozen")
                {
                    child.ActivityInstanceId = CloneAi(sail, kit, ai, context, child.FissionCohortId, insertTasks: false).ActivityInstanceId;
                    child.JoinHold = 1;
                    child.Direction = DirHold;
                    sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, child);
                    continue;
                }
                var batch = Describe(group.Items, group.Verb, child, plan.Named);
                changes.AddRange(batch);
                FireItems(sail, kit, context, ai, child, group.Verb, batch);

                if (string.Equals(group.Verb, "Hold", StringComparison.OrdinalIgnoreCase))
                {
                    child.ActivityInstanceId = ai.ActivityInstanceId;
                    child.Direction = DirHold;
                    sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, child);
                    ai.FissionCohortId = child.FissionCohortId;
                    sail.Storages.GetRequired<IActivityInstanceStorage>().Update(kit, ai);
                    continue;
                }

                var tokenAi = CloneAi(sail, kit, ai, context, child.FissionCohortId, insertTasks: true);
                child.ActivityInstanceId = tokenAi.ActivityInstanceId;
                sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, child);

                var nested = CloneCommand(context, tokenAi, child.FissionCohortId);
                nested.TaskId = FirstOpenTaskId(sail, kit, tokenAi, context.UserId);
                if (!string.IsNullOrEmpty(nested.TaskId))
                    undo.InternalTasks.Add(nested.TaskId);
                nested.FissionSplitNested = true;
                nested.ItemDecisions = null;

                if (string.Equals(group.Verb, "Approve", StringComparison.OrdinalIgnoreCase))
                {
                    if (ShouldHoldAfterApprove(sail, kit, child))
                        nested.FissionHoldContinue = true;
                    var run = new RunLane(sail, kit, nested).Execute();
                    if (run == null || run.Status != WfExecutedStatus.Success)
                    {
                        CopyIfFailed(run, result);
                        throw new WorkflowException(run?.Message ?? "裂变通过子群办理失败。");
                    }

                }
                else if (string.Equals(group.Verb, "Resend", StringComparison.OrdinalIgnoreCase))
                {
                    var resent = new ResendLane(sail, kit, nested).Execute();
                    if (resent == null || resent.Status != WfExecutedStatus.Success)
                    {
                        CopyIfFailed(resent, result);
                        throw new WorkflowException(resent?.Message ?? "裂变返送子群办理失败。");
                    }
                }
                else if (string.Equals(group.Verb, "SendBack", StringComparison.OrdinalIgnoreCase))
                {
                    ApplySendBackTarget(sail, kit, ai, nested, group.SendBackTargetActivityId, context);
                    var back = new SendBackLane(sail, kit, nested).Execute();
                    if (back == null || back.Status != WfExecutedStatus.Success)
                    {
                        CopyIfFailed(back, result);
                        throw new WorkflowException(back?.Message ?? "裂变退回子群办理失败。");
                    }

                }
                else if (string.Equals(group.Verb, "Reject", StringComparison.OrdinalIgnoreCase))
                {
                    ApplyRejectItems(sail, kit, context, child, group.Items);
                    CloseCohort(sail, kit, child, CohortRejected, tokenAi);
                }
            }

            result.Status = WfExecutedStatus.Success;
            result.Message = "Fission split.";
            TryReleaseJoin(sail, kit, context, parent.ProcessInstanceId, result);
            EnsureJoinHoldTokens(sail, kit, parent.ProcessInstanceId, context);
            StampFinishOutcome(sail, kit, parent.ProcessInstanceId, result);
            if (!retaining) SaveSplit(sail, kit, context, parent, undo);
            FireSplitHook(sail, kit, context, ai, parent, before, changes);
        }

        static bool IsExplicitJoin(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort)
        {
            if (string.IsNullOrEmpty(cohort.ActivityInstanceId)) return false;
            var ai = sail.ManagerFactory.Activities.GetById(kit, cohort.ActivityInstanceId);
            if (ai == null) return false;
            var pi = sail.ManagerFactory.ProcessInstances.GetById(kit, cohort.ProcessInstanceId);
            var model = sail.ProcessModelFactory.CreateByProcessInstance(kit, pi);
            if (model.GetActivity(ai.ActivityId)?.FissionJoin == true) return true;
            var edges = model.GetForwardTransitionList(ai.ActivityId);
            if (edges?.Count != 1) return false;
            var next = model.GetActivity(edges[0].ToActivityId);
            return next?.ActivityType == ActivityTypeEnum.GatewayNode && next.FissionJoin;
        }

        static HashSet<string> PendingAt(SailClient sail, SQLBuilder kit, string id, string activityId)
        {
            var value = GetVar(sail, kit, id, VarJoinReleased + "." + activityId);
            return string.IsNullOrEmpty(value) || value == "0"
                ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                : value.Split(',').ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        static bool ThresholdReleased(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort)
        {
            if (string.IsNullOrEmpty(cohort.ActivityInstanceId)) return false;
            var ai = sail.ManagerFactory.Activities.GetById(kit, cohort.ActivityInstanceId);
            return ai != null && PendingAt(sail, kit, cohort.ProcessInstanceId, ai.ActivityId).Count > 0;
        }

        static bool ShouldHoldAfterApprove(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort)
        {
            var policy = LoadPolicy(sail, kit, cohort.ProcessInstanceId);
            if (!string.IsNullOrEmpty(cohort.BranchId) || IsExplicitJoin(sail, kit, cohort)) return true;
            if (string.Equals(policy.JoinPolicy, PolicyPartialRelease, StringComparison.OrdinalIgnoreCase))
                return false;
            if (Same(policy.JoinPolicy, PolicyThreshold))
                policy.JoinReleased = ThresholdReleased(sail, kit, cohort);
            if (policy.JoinReleased
                && string.Equals(policy.JoinPolicy, PolicyThreshold, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(policy.ThresholdRemainder, RemainderWait, StringComparison.OrdinalIgnoreCase))
                return false;

            var live = CountLiveItems(sail, kit, cohort.ProcessInstanceId);
            if (live <= 0)
                return false;
            var arrived = CountArrivedItems(sail, kit, cohort.ProcessInstanceId);
            return !IsJoinReleasable(
                policy.JoinPolicy,
                policy.Threshold,
                policy.ThresholdRemainder,
                policy.JoinReleased,
                arrived,
                live);
        }

        static void TryReleaseJoin(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            string processInstanceId,
            WfExecutedResult result)
        {
            if (string.IsNullOrEmpty(context?.CohortId)) return;
            var scope = ReloadCohort(sail, kit, context.CohortId);
            if (scope == null) return;
            var scopedItems = ScopeItems(sail, kit, scope);
            var live = LiveCountOf(scopedItems);
            if (live <= 0) return;
            var arrived = ArrivedCountOf(scopedItems);
            if (!string.IsNullOrEmpty(scope.BranchId) && arrived < live) return;
            var policy = LoadPolicy(sail, kit, processInstanceId);

            var holds = sail.Storages.GetRequired<IFissionCohortStorage>()
                .ListByProcessInstance(kit, processInstanceId)
                .Where(c => string.Equals(c.State, CohortLive, StringComparison.OrdinalIgnoreCase)
                            && Same(c.BranchId, scope.BranchId) && c.JoinHold == 1)
                .ToList();
            if (holds.Count == 0)
                return;

            if (Same(policy.JoinPolicy, PolicyThreshold))
            {
                var holdAi = sail.ManagerFactory.Activities.GetById(kit, holds[0].ActivityInstanceId);
                var pending = PendingAt(sail, kit, processInstanceId, holdAi.ActivityId);
                policy.JoinReleased = pending.Count > 0;
                if (policy.JoinReleased && Same(policy.ThresholdRemainder, RemainderWait))
                {
                    // 等余量时已离开该岗的行不再进入分母，即使仍在下游办理。
                    live = LiveCountOf(scopedItems.Where(i => pending.Contains(i.FissionItemId)));
                    arrived = ArrivedCountOf(scopedItems.Where(i => pending.Contains(i.FissionItemId)));
                }
            }
            if (!IsJoinReleasable(policy.JoinPolicy, policy.Threshold, policy.ThresholdRemainder, policy.JoinReleased, arrived, live))
                return;
            if (holds.Any(c => IsExplicitJoin(sail, kit, c)) && arrived < live) return;
            var lead = holds[0];
            var ai = string.IsNullOrWhiteSpace(lead.ActivityInstanceId)
                ? null
                : sail.ManagerFactory.Activities.GetById(kit, lead.ActivityInstanceId);
            if (ai == null)
                return;

            if (holds.Skip(1).Any(c => !Same(ai.ActivityId, sail.ManagerFactory.Activities.GetById(kit, c.ActivityInstanceId)?.ActivityId)))
                throw new WorkflowException("不同活动的等待群不能跨岗汇聚。");
            foreach (var extra in holds.Skip(1))
                FuseInto(sail, kit, extra, lead);

            var table = ResolveBatchTable(sail, kit, lead.ProcessId, lead.ProcessInstanceId);
            var itemStore = sail.Storages.GetRequired<IFissionItemStorage>();
            var now = sail.Clock.Now;
            var departing = new List<FissionItemEntity>();
            var released = !string.Equals(policy.JoinPolicy, PolicyWaitAll, StringComparison.OrdinalIgnoreCase);
            foreach (var item in scopedItems)
            {
                if (!string.Equals(item.State, StatePassedHold, StringComparison.OrdinalIgnoreCase))
                    continue;
                departing.Add(item);
                item.State = released ? StateReleased : StateInPack;
                item.Frozen = 0;
                item.FissionCohortId = lead.FissionCohortId;
                item.UpdatedDateTime = now;
                UpdateMember(sail, kit, lead, item, table);
            }

            FireItems(sail, kit, context, ai, lead, StateReleased, Describe(departing, StateReleased, lead));
            lead.JoinHold = 0;
            lead.Direction = DirForward;
            RefreshCount(sail, kit, lead);
            var pi = sail.ManagerFactory.ProcessInstances.GetById(kit, processInstanceId);
            if (Same(policy.JoinPolicy, PolicyThreshold))
            {
                // 只有本岗实际放行部分明细时才有余量，上一岗整批通过不改变下一岗的门槛。
                var left = arrived < live
                    ? string.Join(",", scopedItems.Where(i => !IsTerminal(i.State) && !Same(i.FissionCohortId, lead.FissionCohortId))
                        .Select(i => i.FissionItemId))
                    : "0";
                SaveVar(sail, kit, pi, VarJoinReleased + "." + ai.ActivityId, left);
            }
            else if (arrived < live)
                SaveVar(sail, kit, pi, VarJoinReleased, "1");

            ai = sail.ManagerFactory.Activities.GetById(kit, ai.ActivityInstanceId) ?? ai;
            CloseOpenTasks(sail, kit, ai, context);
            if (ai.ActivityState != (short)ActivityStateEnum.Completed)
                sail.ManagerFactory.Activities.Complete(kit, ai.ActivityInstanceId, context);
            ai = sail.ManagerFactory.Activities.GetById(kit, ai.ActivityInstanceId) ?? ai;
            ai.ActivityState = (short)ActivityStateEnum.Completed;

            var releaseCtx = CloneCommand(context, ai, lead.FissionCohortId);
            // 驳回/退回触发放行时，不能把逆向命令的办理人袋带到前进路径。
            var saved = NextStepUtility.DeserializeNextStepPerformers(ai.NextStepPerformers, sail.JsonSerializer);
            if (saved?.Count > 0 && (releaseCtx.NextActivityPerformers?.Count != 1 ||
                !saved.Keys.Any(k => releaseCtx.NextActivityPerformers.ContainsKey(k))))
                releaseCtx.NextActivityPerformers = saved;
            var model = sail.ProcessModelFactory.CreateByProcessInstance(kit, sail.ProcessInstances.GetById(kit, processInstanceId));
            var edges = model.GetForwardTransitionList(ai.ActivityId);
            if (edges?.Count == 1 && model.GetActivity(edges[0].ToActivityId)?.ActivityType == ActivityTypeEnum.EndNode)
                releaseCtx.NextActivityPerformers = NextStepUtility.CreateNextStepPerformerList(edges[0].ToActivityId, context.UserId, context.UserName);
            releaseCtx.FissionSplitNested = true;
            releaseCtx.FissionHoldContinue = false;
            using (FlowCommandAmbient.Push(releaseCtx))
                ContinueHeldActivity(sail, kit, ai, releaseCtx);
            var moved = ReloadCohort(sail, kit, lead.FissionCohortId);
            if (Same(moved.State, CohortLive)) AttachOpenWorkItems(sail, kit, moved);
            StampFinishOutcome(sail, kit, processInstanceId, result);
        }

        static void ContinueHeldActivity(SailClient sail, SQLBuilder kit, ActivityInstanceEntity ai, FlowCommandContext context)
        {
            var processInstance = sail.ManagerFactory.ProcessInstances.GetById(kit, ai.ProcessInstanceId);
            var processModel = sail.ProcessModelFactory.CreateByProcessInstance(kit, processInstance);
            var resource = sail.RuntimeFactory.CreateActivityResource(
                context,
                context?.NextActivityPerformers,
                context?.Conditions);
            var forward = ActivityForwardContext.CreateRunningContextByActivity(
                ai, processModel, resource, false, kit, sail);
            // 会签已在各席位完成 Leave。汇聚放行只续走主活动，不重复执行会签。
            var created = forward.CurrentActivity?.MultiSignDetail?.ComplexType == sailflow.xml.ComplexTypeEnum.SignTogether
                && string.IsNullOrEmpty(ai.MainActInstanceId)
                ? new NodeMediatorTask(forward, kit, sail)
                : sail.MediatorFactory.CreateNodeMediator(forward, kit);
            if (created is NodeMediator mediator)
            {
                mediator.LinkContext.FromActivityInstance = ai;
                mediator.ContinueForwardCurrentNode(false, kit);
            }
        }

        static bool TryFuseAfterArrival(
            SailClient sail,
            SQLBuilder kit,
            FissionCohortEntity returning,
            FlowCommandContext context,
            WfExecutedResult result, bool isReturn = false)
        {
            var policy = LoadPolicy(sail, kit, returning.ProcessInstanceId);
            var canFuse = policy.FuseSameActivity && !Same(policy.ReturnFuse, ReturnFuseNever)
                && !Same(policy.LateItemArrival, LateReenter);
            if (canFuse && TryFuse(sail, kit, returning))
                return true;

            // 返送只到原复审岗。迟到策略在随后前进到下游时判断，独立于是否允许熔合。
            var late = !isReturn && policy.JoinReleased && !string.IsNullOrWhiteSpace(returning.BackSrcActInstanceId);
            if (late && string.Equals(policy.LateItemArrival, LateReject, StringComparison.OrdinalIgnoreCase)
                && !HasPeerOpenOrHold(sail, kit, returning))
            {
                return Reject(result, FissionReasonCodes.FissionLateItemRejected, "主群已离开，迟到明细按策略拒绝再入。");
            }
            if (isReturn && string.Equals(policy.ReturnFuse, ReturnFuseRejectIfGone, StringComparison.OrdinalIgnoreCase)
                && !HasPeerOpenOrHold(sail, kit, returning)
                && string.Equals(returning.Direction, DirForward, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(returning.BackSrcActInstanceId))
            {
                return Reject(result, FissionReasonCodes.FissionLateItemRejected, "回归目标岗主群已离开，按策略拒绝熔合。");
            }
            return true;
        }

        static bool Compatible(SailClient sail, SQLBuilder kit, FissionCohortEntity arriving,
            ActivityInstanceEntity ai, FissionCohortEntity peer, ActivityInstanceEntity target)
        {
            // 返送落地后原退回来源只用于履历。等待和暂缓均视作该岗前进中的令牌。
            string Direction(FissionCohortEntity c) => Same(c.Direction, DirHold) ? DirForward : c.Direction;
            string Source(FissionCohortEntity c) => Same(c.Direction, DirBackward) ? c.BackSrcActInstanceId ?? "" : "";
            if (!Same(arriving.BranchId, peer.BranchId)) return false;
            if (!Same(Direction(arriving), Direction(peer)) || !Same(Source(arriving), Source(peer))) return false;
            HashSet<string> Owners(ActivityInstanceEntity a) => new HashSet<string>(
                sail.ManagerFactory.Tasks.GetTaskListByActivity(kit, a.ProcessInstanceId, a.ActivityInstanceId)
                    .Where(t => t.TaskState == (short)TaskStateEnum.Waiting || t.TaskState == (short)TaskStateEnum.Reading)
                    .Select(t => t.SignId).Where(id => !string.IsNullOrWhiteSpace(id)), StringComparer.OrdinalIgnoreCase);
            var owners = Owners(target);
            return owners.Count > 0 && owners.SetEquals(Owners(ai));
        }

        static bool TryFuse(SailClient sail, SQLBuilder kit, FissionCohortEntity returning)
        {
            var ai = string.IsNullOrWhiteSpace(returning.ActivityInstanceId)
                ? null
                : sail.ManagerFactory.Activities.GetById(kit, returning.ActivityInstanceId);
            if (ai == null || !Same(returning.State, CohortLive))
                return false;

            var peers = sail.Storages.GetRequired<IFissionCohortStorage>()
                .ListByProcessInstance(kit, returning.ProcessInstanceId)
                .Where(c => string.Equals(c.State, CohortLive, StringComparison.OrdinalIgnoreCase)
                            && !string.Equals(c.FissionCohortId, returning.FissionCohortId, StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var peer in peers)
            {
                if (string.IsNullOrWhiteSpace(peer.ActivityInstanceId))
                    continue;
                var peerAi = sail.ManagerFactory.Activities.GetById(kit, peer.ActivityInstanceId);
                if (peerAi == null)
                    continue;
                var open = peerAi.ActivityState == (short)ActivityStateEnum.Ready
                           || peerAi.ActivityState == (short)ActivityStateEnum.Running
                           || peerAi.ActivityState == (short)ActivityStateEnum.Suspended
                           || peer.JoinHold == 1;
                if (!CanAutoFuse(ai.ActivityId, peerAi.ActivityId, open) || !Compatible(sail, kit, returning, ai, peer, peerAi))
                    continue;
                FuseInto(sail, kit, returning, peer);
                FreezePassed(sail, kit, peer);
                return true;
            }
            return false;
        }

        static void FuseInto(SailClient sail, SQLBuilder kit, FissionCohortEntity from, FissionCohortEntity into)
        {
            var now = sail.Clock.Now;
            var table = ResolveBatchTable(sail, kit, into.ProcessId, into.ProcessInstanceId);
            var itemStore = sail.Storages.GetRequired<IFissionItemStorage>();
            foreach (var item in ListCohortItems(sail, kit, from))
            {
                item.FissionCohortId = into.FissionCohortId;
                if (string.Equals(item.State, StateReturned, StringComparison.OrdinalIgnoreCase))
                    item.State = StateInPack;
                item.UpdatedDateTime = now;
                UpdateMember(sail, kit, into, item, table);
            }

            if (!string.IsNullOrWhiteSpace(from.ActivityInstanceId)
                && !string.Equals(from.ActivityInstanceId, into.ActivityInstanceId, StringComparison.OrdinalIgnoreCase))
            {
                var fromAi = sail.ManagerFactory.Activities.GetById(kit, from.ActivityInstanceId);
                if (fromAi != null && (fromAi.ActivityState == (short)ActivityStateEnum.Ready
                    || fromAi.ActivityState == (short)ActivityStateEnum.Running))
                {
                    sail.ManagerFactory.Tasks.CloseAllOpenTasksOnActivity(kit, fromAi, FlowCommandAmbient.Current);
                    sail.ManagerFactory.Activities.Cancel(kit, fromAi.ActivityInstanceId, FlowCommandAmbient.Current);
                }
            }

            from.State = CohortJoined;
            from.UpdatedDateTime = now;
            sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, from);
            RefreshCount(sail, kit, into);
            var intoAi = string.IsNullOrWhiteSpace(into.ActivityInstanceId)
                ? null
                : sail.ManagerFactory.Activities.GetById(kit, into.ActivityInstanceId);
            if (!HasOpenWorkItem(sail, kit, into.ProcessInstanceId, intoAi?.ActivityId))
                EnsureHoldToken(sail, kit, into, FlowCommandAmbient.Current);
        }

        static void FreezePassed(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort)
        {
            var table = ResolveBatchTable(sail, kit, cohort.ProcessId, cohort.ProcessInstanceId);
            var store = sail.Storages.GetRequired<IFissionItemStorage>();
            var now = sail.Clock.Now;
            foreach (var item in ListCohortItems(sail, kit, cohort))
            {
                if (!string.Equals(item.State, StatePassedHold, StringComparison.OrdinalIgnoreCase)
                    && item.Frozen != 1)
                    continue;
                item.Frozen = 1;
                item.UpdatedDateTime = now;
                UpdateMember(sail, kit, cohort, item, table);
            }
        }

        static void EnsureJoinHoldTokens(
            SailClient sail,
            SQLBuilder kit,
            string processInstanceId,
            FlowCommandContext context)
        {
            var holds = sail.Storages.GetRequired<IFissionCohortStorage>()
                .ListByProcessInstance(kit, processInstanceId)
                .Where(c => string.Equals(c.State, CohortLive, StringComparison.OrdinalIgnoreCase)
                            && c.JoinHold == 1)
                .ToList();
            foreach (var hold in holds)
            {
                if (!ListCohortItems(sail, kit, hold).Any(IsHandleable))
                    continue;
                var ai = string.IsNullOrWhiteSpace(hold.ActivityInstanceId)
                    ? null
                    : sail.ManagerFactory.Activities.GetById(kit, hold.ActivityInstanceId);
                if (!HasOpenWorkItem(sail, kit, processInstanceId, ai?.ActivityId))
                    EnsureHoldToken(sail, kit, hold, context);
            }
        }

        static bool HasOpenWorkItem(SailClient sail, SQLBuilder kit, string processInstanceId, string activityId)
        {
            return sail.Storages.GetRequired<IActivityInstanceStorage>()
                .ListByProcessInstance(kit, processInstanceId)
                .Any(a => a.WorkItemType == (short)WorkItemTypeEnum.IsWorkItem
                          && (a.ActivityState == (short)ActivityStateEnum.Ready
                              || a.ActivityState == (short)ActivityStateEnum.Running
                              || a.ActivityState == (short)ActivityStateEnum.Suspended)
                          && (string.IsNullOrWhiteSpace(activityId)
                              || string.Equals(a.ActivityId, activityId, StringComparison.OrdinalIgnoreCase)));
        }

        static void EnsureHoldToken(
            SailClient sail,
            SQLBuilder kit,
            FissionCohortEntity cohort,
            FlowCommandContext context)
        {
            if (cohort == null || string.IsNullOrWhiteSpace(cohort.ActivityInstanceId))
                return;
            var ai = sail.ManagerFactory.Activities.GetById(kit, cohort.ActivityInstanceId);
            if (ai == null)
                return;

            if (ai.ActivityState == (short)ActivityStateEnum.Completed
                || ai.ActivityState == (short)ActivityStateEnum.Sendbacked)
            {
                ai.ActivityState = (short)ActivityStateEnum.Ready;
                ai.EndedDateTime = null;
                ai.EndedUserId = null;
                ai.EndedUserName = null;
                ai.FissionCohortId = cohort.FissionCohortId;
                sail.Storages.GetRequired<IActivityInstanceStorage>().Update(kit, ai);
            }

            var tasks = sail.ManagerFactory.Tasks.GetTaskListByActivity(kit, ai.ProcessInstanceId, ai.ActivityInstanceId);
            if (tasks.Any(t => t.TaskState == (short)TaskStateEnum.Waiting || t.TaskState == (short)TaskStateEnum.Reading))
                return;

            var performers = new PerformerList();
            foreach (var task in tasks)
            {
                if (string.IsNullOrWhiteSpace(task.SignId))
                    continue;
                if (performers.Any(p => string.Equals(p.UserId, task.SignId, StringComparison.OrdinalIgnoreCase)))
                    continue;
                performers.Add(new Performer(task.SignId, task.SignName ?? task.SignId));
            }
            if (performers.Count == 0 && !string.IsNullOrWhiteSpace(context?.UserId))
                performers.Add(new Performer(context.UserId, context.UserName ?? context.UserId));
            if (performers.Count == 0)
                return;
            sail.ManagerFactory.Tasks.Insert(kit, ai, performers, context ?? new FlowCommandContext
            {
                UserId = ai.CreatedUserId,
                UserName = ai.CreatedUserName
            });
        }

        static void HoldCohort(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort)
        {
            var now = sail.Clock.Now;
            var table = ResolveBatchTable(sail, kit, cohort.ProcessId, cohort.ProcessInstanceId);
            var store = sail.Storages.GetRequired<IFissionItemStorage>();
            foreach (var item in ListCohortItems(sail, kit, cohort))
            {
                if (IsTerminal(item.State))
                    continue;
                item.State = StatePassedHold;
                item.Frozen = 1;
                item.UpdatedDateTime = now;
                UpdateMember(sail, kit, cohort, item, table);
            }
            cohort.JoinHold = 1;
            cohort.Direction = DirHold;
            cohort.UpdatedDateTime = now;
            sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, cohort);
        }

        static void MoveCohortForward(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort, FlowCommandContext context, ActivityInstanceEntity ai)
        {
            cohort.JoinHold = 0;
            cohort.Direction = DirForward;
            AttachOpenWorkItems(sail, kit, cohort);
            var now = sail.Clock.Now;
            var table = ResolveBatchTable(sail, kit, cohort.ProcessId, cohort.ProcessInstanceId);
            var store = sail.Storages.GetRequired<IFissionItemStorage>();
            var policy = LoadPolicy(sail, kit, cohort.ProcessInstanceId);
            if (Same(policy.JoinPolicy, PolicyThreshold))
                policy.JoinReleased = PendingAt(sail, kit, cohort.ProcessInstanceId, ai.ActivityId).Count > 0;
            var wave = new List<FissionItemEntity>();
            var released = string.Equals(policy.JoinPolicy, PolicyPartialRelease, StringComparison.OrdinalIgnoreCase)
                           || (policy.JoinReleased
                               && string.Equals(policy.JoinPolicy, PolicyThreshold, StringComparison.OrdinalIgnoreCase)
                               && !string.Equals(policy.ThresholdRemainder, RemainderWait, StringComparison.OrdinalIgnoreCase));
            foreach (var item in ListCohortItems(sail, kit, cohort))
            {
                if (IsTerminal(item.State))
                    continue;
                if (released && !Same(item.State, StateReleased)) wave.Add(item);
                item.State = released ? StateReleased : StateInPack;
                item.Frozen = 0;
                item.UpdatedDateTime = now;
                UpdateMember(sail, kit, cohort, item, table);
            }
            FireItems(sail, kit, context, ai, cohort, StateReleased, Describe(wave, StateReleased, cohort));
            if (released)
                SaveVar(sail, kit, sail.ManagerFactory.ProcessInstances.GetById(kit, cohort.ProcessInstanceId), VarJoinReleased, "1");
        }

        static void AttachOpenWorkItems(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort)
        {
            var open = FindOpenAiForCohort(sail, kit, cohort)
                ?? FindNewestOpenWorkItem(sail, kit, cohort.ProcessInstanceId, unboundOnly: true);
            if (open == null)
                return;
            if (string.IsNullOrWhiteSpace(open.FissionCohortId)
                || string.Equals(open.FissionCohortId, cohort.FissionCohortId, StringComparison.OrdinalIgnoreCase))
            {
                open.FissionCohortId = cohort.FissionCohortId;
                sail.Storages.GetRequired<IActivityInstanceStorage>().Update(kit, open);
                cohort.ActivityInstanceId = open.ActivityInstanceId;
                cohort.UpdatedDateTime = sail.Clock.Now;
                sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, cohort);
            }
        }

        static void StampFinishOutcome(SailClient sail, SQLBuilder kit, string processInstanceId, WfExecutedResult result)
        {
            var pi = sail.ManagerFactory.ProcessInstances.GetById(kit, processInstanceId);
            if (pi == null || pi.ProcessState != (short)ProcessStateEnum.Completed)
                return;
            var table = ResolveBatchTable(sail, kit, pi.ProcessId, processInstanceId);
            var items = sail.Storages.GetRequired<IFissionItemStorage>().ListByProcessInstance(kit, processInstanceId, table);
            if (!items.Any(x => string.Equals(x.State, StateRejected, StringComparison.OrdinalIgnoreCase)))
                return;
            result.FinishOutcome = FinishPartial;
            SaveVar(sail, kit, pi, FinishOutcomeVar, FinishPartial);
        }

        static FissionPlan BuildPlan(
            IList<FissionItemEntity> members,
            IList<FissionItemDecision> decisions,
            string defaultVerb,
            FlowCommandContext context)
        {
            var named = new Dictionary<string, FissionItemDecision>(StringComparer.OrdinalIgnoreCase);
            if (decisions != null)
            {
                var byPk = members
                    .Where(x => !string.IsNullOrWhiteSpace(x.ItemBizPK))
                    .ToDictionary(x => x.ItemBizPK, StringComparer.OrdinalIgnoreCase);
                foreach (var d in decisions)
                {
                    if (!string.IsNullOrWhiteSpace(d.ItemId))
                    {
                        named[d.ItemId] = d;
                        continue;
                    }
                    if (!string.IsNullOrWhiteSpace(d.ItemBizPK)
                        && byPk.TryGetValue(d.ItemBizPK, out var hit)
                        && !string.IsNullOrWhiteSpace(hit.FissionItemId))
                        named[hit.FissionItemId] = d;
                }
            }

            var groups = new Dictionary<string, FissionGroup>(StringComparer.OrdinalIgnoreCase);
            var unnamedHold = named.Count > 0;
            foreach (var item in members)
            {
                string verb;
                string target = null;
                if (named.TryGetValue(item.FissionItemId, out var decision))
                {
                    verb = NormalizeVerb(decision.Verb, defaultVerb);
                    target = Same(verb, "SendBack") ? decision.SendBackTargetActivityId?.Trim() : null;
                }
                else if (unnamedHold)
                {
                    verb = context?.FissionUnnamedApprove == true ? "Approve" : "Hold";
                }
                else
                {
                    verb = NormalizeVerb(defaultVerb, "Approve");
                }

                // 通过袋上的 NextActivityPerformers 是前进下一岗，不能当成退回落点
                if (string.Equals(verb, "SendBack", StringComparison.OrdinalIgnoreCase)
                    && string.IsNullOrWhiteSpace(target)
                    && string.Equals(defaultVerb, "SendBack", StringComparison.OrdinalIgnoreCase))
                    target = context?.NextActivityPerformers?.Keys.FirstOrDefault();

                var key = verb + "|" + (target ?? "");
                if (!groups.TryGetValue(key, out var group))
                {
                    group = new FissionGroup { Verb = verb, SendBackTargetActivityId = target };
                    groups[key] = group;
                }
                group.Items.Add(item);
            }

            return new FissionPlan
            {
                NeedsSplit = groups.Count > 1,
                DefaultVerb = defaultVerb,
                Named = named,
                Groups = groups.Values.ToList()
            };
        }

        static bool Same(string x, string y) => string.Equals(x, y, StringComparison.OrdinalIgnoreCase);

        static string NormalizeVerb(string verb, string fallback)
        {
            if (string.IsNullOrWhiteSpace(verb))
                return fallback ?? "Approve";
            if (verb.Equals("Run", StringComparison.OrdinalIgnoreCase)
                || verb.Equals("Approve", StringComparison.OrdinalIgnoreCase))
                return "Approve";
            if (verb.Equals("SendBack", StringComparison.OrdinalIgnoreCase))
                return "SendBack";
            if (verb.Equals("Reject", StringComparison.OrdinalIgnoreCase))
                return "Reject";
            if (verb.Equals("Hold", StringComparison.OrdinalIgnoreCase))
                return "Hold";
            if (verb.Equals("Resend", StringComparison.OrdinalIgnoreCase))
                return "Resend";
            return fallback ?? "Approve";
        }

        static FissionCohortEntity CreateChildCohort(
            SailClient sail,
            SQLBuilder kit,
            FissionCohortEntity parent,
            FissionGroup group,
            DateTime now)
        {
            var child = new FissionCohortEntity
            {
                ParentId = parent.FissionCohortId,
                BranchId = parent.BranchId,
                ProcessInstanceId = parent.ProcessInstanceId,
                ProcessId = parent.ProcessId,
                Direction = string.Equals(group.Verb, "SendBack", StringComparison.OrdinalIgnoreCase) ? DirBackward : DirForward,
                State = CohortLive,
                ItemCount = group.Items.Count,
                Generation = (parent.Generation ?? 0) + 1,
                BackSrcActInstanceId = parent.BackSrcActInstanceId,
                JoinHold = 0,
                CreatedDateTime = now,
                UpdatedDateTime = now
            };
            sail.Storages.GetRequired<IFissionCohortStorage>().Insert(kit, child);
            return child;
        }

        static void ReassignItems(
            SailClient sail,
            SQLBuilder kit,
            FissionCohortEntity child,
            IList<FissionItemEntity> items,
            string verb,
            DateTime now)
        {
            var table = ResolveBatchTable(sail, kit, child.ProcessId, child.ProcessInstanceId);
            var store = sail.Storages.GetRequired<IFissionItemStorage>();
            foreach (var item in items)
            {
                item.FissionCohortId = child.FissionCohortId;
                item.Generation = child.Generation;
                item.UpdatedDateTime = now;
                if (string.Equals(verb, "Hold", StringComparison.OrdinalIgnoreCase))
                    item.State = StateInPack;
                UpdateMember(sail, kit, child, item, table);
            }
        }

        static void ApplyRejectItems(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            FissionCohortEntity cohort,
            IList<FissionItemEntity> items)
        {
            var now = sail.Clock.Now;
            var table = ResolveBatchTable(sail, kit, cohort.ProcessId, cohort.ProcessInstanceId);
            var store = sail.Storages.GetRequired<IFissionItemStorage>();
            foreach (var item in items)
            {
                item.State = StateRejected;
                item.Frozen = 1;
                item.UpdatedDateTime = now;
                UpdateMember(sail, kit, cohort, item, table);
            }
        }

        static void CloseCohort(
            SailClient sail,
            SQLBuilder kit,
            FissionCohortEntity cohort,
            string state,
            ActivityInstanceEntity ai)
        {
            cohort.State = state;
            cohort.ItemCount = 0;
            cohort.UpdatedDateTime = sail.Clock.Now;
            sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, cohort);
            if (ai != null)
            {
                CloseOpenTasks(sail, kit, ai, FlowCommandAmbient.Current);
                sail.ManagerFactory.Activities.Complete(kit, ai.ActivityInstanceId, FlowCommandAmbient.Current);
            }
        }

        static ActivityInstanceEntity CloneAi(
            SailClient sail,
            SQLBuilder kit,
            ActivityInstanceEntity source,
            FlowCommandContext context,
            string cohortId,
            bool insertTasks)
        {
            var clone = sail.ManagerFactory.Activities.CreateActivityInstanceObject(source);
            clone.ActivityInstanceId = null;
            clone.FissionCohortId = cohortId;
            clone.ActivityState = (short)ActivityStateEnum.Ready;
            clone.EndedDateTime = null;
            clone.EndedUserId = null;
            clone.EndedUserName = null;
            clone.BackwardType = source.BackwardType;
            clone.BackSrcActInstanceId = source.BackSrcActInstanceId;
            clone.BackOrgActInstanceId = source.BackOrgActInstanceId;
            sail.ManagerFactory.Activities.Insert(kit, clone, context);
            if (!insertTasks)
                return clone;

            var performers = new PerformerList();
            foreach (var task in CollectActivityTasks(sail, kit, source))
            {
                if (string.IsNullOrWhiteSpace(task.SignId)
                    || task.TaskState == (short)TaskStateEnum.Closed || task.TaskState == (short)TaskStateEnum.Canceled
                    || performers.Any(p => Same(p.UserId, task.SignId)))
                    continue;
                performers.Add(new Performer(task.SignId, task.SignName ?? task.SignId));
            }
            if (performers.Count == 0 && !string.IsNullOrWhiteSpace(context?.UserId))
                performers.Add(new Performer(context.UserId, context.UserName ?? context.UserId));
            sail.ManagerFactory.Tasks.Insert(kit, clone, performers, context);
            return clone;
        }

        static void CloseOpenTasks(SailClient sail, SQLBuilder kit, ActivityInstanceEntity ai, FlowCommandContext context)
        {
            var tasks = sail.ManagerFactory.Tasks.GetTaskListByActivity(kit, ai.ProcessInstanceId, ai.ActivityInstanceId);
            foreach (var task in tasks)
            {
                if (task.TaskState != (short)TaskStateEnum.Waiting && task.TaskState != (short)TaskStateEnum.Reading)
                    continue;
                sail.ManagerFactory.Tasks.Complete(kit, task.TaskId, context ?? new FlowCommandContext());
            }
        }

        static IList<sailflow.data.TaskEntity> CollectActivityTasks(SailClient sail, SQLBuilder kit, ActivityInstanceEntity source)
        {
            var tasks = new List<sailflow.data.TaskEntity>();
            if (source == null)
                return tasks;
            var container = LiftCohortContainer(sail, kit, source);
            foreach (var ai in EnumerateSeatActivities(sail, kit, container))
                tasks.AddRange(sail.ManagerFactory.Tasks.GetTaskListByActivity(kit, ai.ProcessInstanceId, ai.ActivityInstanceId));
            return tasks;
        }

        static ActivityInstanceEntity LiftCohortContainer(SailClient sail, SQLBuilder kit, ActivityInstanceEntity ai)
        {
            if (ai == null || string.IsNullOrEmpty(ai.MainActInstanceId))
                return ai;
            return sail.ManagerFactory.Activities.GetById(kit, ai.MainActInstanceId) ?? ai;
        }

        static IEnumerable<ActivityInstanceEntity> EnumerateSeatActivities(SailClient sail, SQLBuilder kit, ActivityInstanceEntity container)
        {
            if (container == null)
                yield break;
            yield return container;
            foreach (var seat in sail.ManagerFactory.Activities.GetActivityMulitipleInstanceWithState(
                         kit, container.ActivityInstanceId, container.ProcessInstanceId, null))
                yield return seat;
        }

        static bool HasPendingHostWork(SailClient sail, SQLBuilder kit, ActivityInstanceEntity ai, FissionCohortEntity cohort)
        {
            if (ai == null || cohort == null)
                return false;
            var containers = new List<ActivityInstanceEntity>();
            var current = LiftCohortContainer(sail, kit, ai);
            if (current != null)
                containers.Add(current);
            foreach (var other in sail.Storages.GetRequired<IActivityInstanceStorage>().ListByProcessInstance(kit, cohort.ProcessInstanceId))
            {
                if (other == null || !string.IsNullOrEmpty(other.MainActInstanceId))
                    continue;
                if (!Same(other.FissionCohortId, cohort.FissionCohortId) || !Same(other.ActivityId, ai.ActivityId))
                    continue;
                if (other.ActivityState != (short)ActivityStateEnum.Ready
                    && other.ActivityState != (short)ActivityStateEnum.Running
                    && other.ActivityState != (short)ActivityStateEnum.Suspended)
                    continue;
                if (containers.Any(c => Same(c.ActivityInstanceId, other.ActivityInstanceId)))
                    continue;
                containers.Add(other);
            }

            var openHost = 0;
            var unfinishedSeats = 0;
            foreach (var container in containers)
            {
                var seats = sail.ManagerFactory.Activities.GetActivityMulitipleInstanceWithState(
                    kit, container.ActivityInstanceId, container.ProcessInstanceId, null);
                if (seats == null || seats.Count == 0)
                {
                    if (container.ActivityState == (short)ActivityStateEnum.Ready
                        || container.ActivityState == (short)ActivityStateEnum.Running
                        || container.ActivityState == (short)ActivityStateEnum.Suspended)
                        unfinishedSeats++;
                }
                else
                {
                    foreach (var seat in seats)
                    {
                        if (seat.ActivityState == (short)ActivityStateEnum.Completed
                            || seat.ActivityState == (short)ActivityStateEnum.Cancelled
                            || seat.ActivityState == (short)ActivityStateEnum.Withdrawed
                            || seat.ActivityState == (short)ActivityStateEnum.Sendbacked)
                            continue;
                        unfinishedSeats++;
                    }
                }

                foreach (var seatAi in EnumerateSeatActivities(sail, kit, container))
                {
                    foreach (var task in sail.ManagerFactory.Tasks.GetTaskListByActivity(kit, seatAi.ProcessInstanceId, seatAi.ActivityInstanceId))
                    {
                        if (!AssigneeRoleHelper.IsHost(task.AssigneeRole))
                            continue;
                        if (task.TaskState == (short)TaskStateEnum.Waiting || task.TaskState == (short)TaskStateEnum.Reading)
                            openHost++;
                    }
                }
            }
            return openHost > 1 || unfinishedSeats > 1;
        }

        static void WriteDecisions(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            FissionCohortEntity cohort,
            IDictionary<string, FissionItemDecision> named,
            string defaultVerb, IList<FissionItemEntity> assigned = null, string targetCohortId = null)
        {
            var store = sail.Storages.GetRequired<IFissionDecisionStorage>();
            var table = ResolveDecisionTable(sail, kit, cohort.ProcessId, cohort.ProcessInstanceId);
            var now = sail.Clock.Now;
            var members = assigned ?? ListCohortItems(sail, kit, cohort);
            foreach (var item in members)
            {
                if (!IsHandleable(item))
                    continue;
                named.TryGetValue(item.FissionItemId, out var decision);
                store.Insert(kit, new FissionDecisionEntity
                {
                    ProcessId = cohort.ProcessId,
                    ProcessInstanceId = cohort.ProcessInstanceId,
                    FissionItemId = item.FissionItemId,
                    FissionCohortId = cohort.FissionCohortId,
                    TargetCohortId = targetCohortId ?? cohort.FissionCohortId,
                    Verb = decision == null && named.Count > 0 ? (context?.FissionUnnamedApprove == true ? "Approve" : "Hold") : NormalizeVerb(decision?.Verb, defaultVerb),
                    ActivityId = decision?.SendBackTargetActivityId,
                    Opinion = decision?.Opinion,
                    Generation = cohort.Generation,
                    CreatedUserId = context?.UserId,
                    CreatedUserName = context?.UserName,
                    CreatedDateTime = now
                }, table);
            }
        }

        static FlowCommandContext CloneCommand(FlowCommandContext source, ActivityInstanceEntity ai, string cohortId)
        {
            var taskId = source?.TaskId;
            return new FlowCommandContext
            {
                UserId = source?.UserId,
                UserName = source?.UserName,
                ProcessId = source?.ProcessId ?? ai.ProcessId,
                Version = source?.Version,
                ProcessInstanceId = ai.ProcessInstanceId,
                ActivityInstanceId = ai.ActivityInstanceId,
                TaskId = taskId,
                BizChannel = source?.BizChannel,
                BizPK = source?.BizPK,
                BizCode = source?.BizCode,
                Conditions = source?.Conditions,
                DynamicVariables = source?.DynamicVariables,
                ControlParameterSheet = source?.ControlParameterSheet,
                NextActivityPerformers = source?.NextActivityPerformers,
                NextPerformerType = source?.NextPerformerType ?? NextPerformerIntTypeEnum.Traced,
                ApprovalStatus = source?.ApprovalStatus ?? ApprovalStatusEnum.Agreed,
                CohortId = cohortId
            };
        }

        static string FirstOpenTaskId(SailClient sail, SQLBuilder kit, ActivityInstanceEntity ai, string userId)
        {
            var tasks = sail.ManagerFactory.Tasks.GetTaskListByActivity(kit, ai.ProcessInstanceId, ai.ActivityInstanceId);
            return tasks.FirstOrDefault(t => Same(t.SignId, userId) &&
                    (t.TaskState == (short)TaskStateEnum.Waiting
                    || t.TaskState == (short)TaskStateEnum.Reading))
                ?.TaskId;
        }

        static void ApplySendBackTarget(SailClient sail, SQLBuilder kit, ActivityInstanceEntity ai, FlowCommandContext nested, string targetActivityId, FlowCommandContext original)
        {
            var people = CollectPerformers(original?.NextActivityPerformers, targetActivityId);
            if (!string.IsNullOrWhiteSpace(targetActivityId) && people.Count == 0)
            {
                var previous = sail.ManagerFactory.Activities.GetPreviousActivityInstanceSimple(kit, ai, targetActivityId);
                if (string.IsNullOrWhiteSpace(previous?.EndedUserId))
                    throw new WorkflowException("未找到指定退回岗的历史办理人，请检查明细退回目标。");
                people.Add(new Performer(previous.EndedUserId, previous.EndedUserName ?? previous.EndedUserId));
            }
            if (!string.IsNullOrWhiteSpace(targetActivityId) && people.Count > 0)
            {
                nested.NextPerformerType = NextPerformerIntTypeEnum.Specific;
                nested.NextActivityPerformers = new Dictionary<string, PerformerList>(StringComparer.OrdinalIgnoreCase)
                {
                    [targetActivityId] = people
                };
                return;
            }

            nested.NextPerformerType = NextPerformerIntTypeEnum.Traced;
            // 混合办理时原袋可能带着前进下一岗，退回子群改走默认上一岗
            nested.NextActivityPerformers = null;
        }

        static PerformerList CollectPerformers(IDictionary<string, PerformerList> map, string preferredKey)
        {
            var list = new PerformerList();
            if (map == null)
                return list;
            if (!string.IsNullOrWhiteSpace(preferredKey))
            {
                if (map.TryGetValue(preferredKey, out var preferred) && preferred != null)
                {
                    foreach (var p in preferred)
                    {
                        if (p != null && !string.IsNullOrWhiteSpace(p.UserId))
                            list.Add(p);
                    }
                }
                return list;
            }

            foreach (var pair in map)
            {
                if (pair.Value == null)
                    continue;
                foreach (var p in pair.Value)
                {
                    if (p != null && !string.IsNullOrWhiteSpace(p.UserId))
                        list.Add(p);
                }
            }
            return list;
        }

        static bool OwnsActivity(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort, ActivityInstanceEntity ai)
        {
            // 群绑定会签主活动。子席位必须能够沿同实例同群的父链回到该活动。
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (ai != null && visited.Add(ai.ActivityInstanceId))
            {
                if (Same(cohort.ActivityInstanceId, ai.ActivityInstanceId)) return true;
                // AndSplitMI 按人复制实例，同实例同群即可办理，不要求绑在同一条 AI 上。
                if (Same(ai.ProcessInstanceId, cohort.ProcessInstanceId)
                    && Same(ai.FissionCohortId, cohort.FissionCohortId))
                    return true;
                if (string.IsNullOrEmpty(ai.MainActInstanceId) || !Same(ai.ProcessInstanceId, cohort.ProcessInstanceId)
                    || !Same(ai.FissionCohortId, cohort.FissionCohortId)) return false;
                ai = sail.ManagerFactory.Activities.GetById(kit, ai.MainActInstanceId);
            }
            return false;
        }

        static FissionCohortEntity ResolveCohort(
            SailClient sail,
            SQLBuilder kit,
            ActivityInstanceEntity ai,
            FlowCommandContext context)
        {
            var store = sail.Storages.GetRequired<IFissionCohortStorage>();
            if (!string.IsNullOrWhiteSpace(context?.CohortId))
                return store.GetById(kit, context.CohortId);
            if (!string.IsNullOrWhiteSpace(ai?.FissionCohortId))
                return store.GetById(kit, ai.FissionCohortId);
            if (!string.IsNullOrWhiteSpace(ai?.ActivityInstanceId))
                return store.GetByActivityInstance(kit, ai.ActivityInstanceId);
            return null;
        }

        static FissionCohortEntity ReloadCohort(SailClient sail, SQLBuilder kit, string cohortId)
            => sail.Storages.GetRequired<IFissionCohortStorage>().GetById(kit, cohortId);

        public static IList<FissionItemEntity> ListCohortItems(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort)
        {
            var table = ResolveBatchTable(sail, kit, cohort.ProcessId, cohort.ProcessInstanceId);
            if (!string.IsNullOrEmpty(cohort.BranchId))
                return ScopeItems(sail, kit, cohort).Where(i => Same(i.FissionCohortId, cohort.FissionCohortId)).ToList();
            return sail.Storages.GetRequired<IFissionItemStorage>().ListByCohort(kit, cohort.FissionCohortId, table);
        }

        static FissionItemEntity ResolveDecisionItem(
            FissionItemDecision decision,
            IDictionary<string, FissionItemEntity> byId,
            IDictionary<string, FissionItemEntity> byPk)
        {
            if (!string.IsNullOrWhiteSpace(decision.ItemId) && byId.TryGetValue(decision.ItemId, out var byItem))
                return byItem;
            if (!string.IsNullOrWhiteSpace(decision.ItemBizPK) && byPk.TryGetValue(decision.ItemBizPK, out var byBiz))
                return byBiz;
            return null;
        }

        static int CountLiveItems(SailClient sail, SQLBuilder kit, string processInstanceId)
        {
            var pi = sail.ManagerFactory.ProcessInstances.GetById(kit, processInstanceId);
            var liveItems = sail.Storages.GetRequired<IFissionItemStorage>()
                .ListByProcessInstance(kit, processInstanceId, ResolveBatchTable(sail, kit, pi?.ProcessId, processInstanceId));
            return JoinLiveCountOf(liveItems);
        }

        static int CountArrivedItems(SailClient sail, SQLBuilder kit, string processInstanceId)
        {
            var pi = sail.ManagerFactory.ProcessInstances.GetById(kit, processInstanceId);
            var arrivedItems = sail.Storages.GetRequired<IFissionItemStorage>()
                .ListByProcessInstance(kit, processInstanceId, ResolveBatchTable(sail, kit, pi?.ProcessId, processInstanceId));
            return ArrivedCountOf(arrivedItems);
        }

        static int CountLiveCohorts(SailClient sail, SQLBuilder kit, string processInstanceId)
            => sail.Storages.GetRequired<IFissionCohortStorage>()
                .ListByProcessInstance(kit, processInstanceId)
                .Count(c => string.Equals(c.State, CohortLive, StringComparison.OrdinalIgnoreCase));

        static void RefreshCount(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort)
        {
            cohort.ItemCount = ListCohortItems(sail, kit, cohort).Count(x => !IsTerminal(x.State));
            cohort.UpdatedDateTime = sail.Clock.Now;
            sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, cohort);
        }

        static ActivityInstanceEntity FindFirstWorkItemAi(SailClient sail, SQLBuilder kit, string processInstanceId)
        {
            return sail.Storages.GetRequired<IActivityInstanceStorage>()
                .ListByProcessInstance(kit, processInstanceId)
                .Where(a => a.WorkItemType == (short)WorkItemTypeEnum.IsWorkItem
                            && (a.ActivityState == (short)ActivityStateEnum.Ready
                                || a.ActivityState == (short)ActivityStateEnum.Running))
                .OrderBy(a => a.CreatedDateTime)
                .FirstOrDefault();
        }

        static ActivityInstanceEntity FindNewestOpenWorkItem(
            SailClient sail,
            SQLBuilder kit,
            string processInstanceId,
            string preferActivityId = null,
            string excludeAi = null, bool unboundOnly = false)
        {
            var list = sail.Storages.GetRequired<IActivityInstanceStorage>()
                .ListByProcessInstance(kit, processInstanceId)
                .Where(a => a.WorkItemType == (short)WorkItemTypeEnum.IsWorkItem
                            && (a.ActivityState == (short)ActivityStateEnum.Ready
                                || a.ActivityState == (short)ActivityStateEnum.Running
                                || a.ActivityState == (short)ActivityStateEnum.Suspended)
                            && (!unboundOnly || string.IsNullOrWhiteSpace(a.FissionCohortId))
                            && (string.IsNullOrWhiteSpace(excludeAi)
                                || !string.Equals(a.ActivityInstanceId, excludeAi, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            if (!string.IsNullOrWhiteSpace(preferActivityId))
            {
                var hit = list.LastOrDefault(a => string.Equals(a.ActivityId, preferActivityId, StringComparison.OrdinalIgnoreCase));
                if (hit != null)
                    return hit;
            }
            return list.OrderByDescending(a => a.CreatedDateTime).FirstOrDefault();
        }

        static ActivityInstanceEntity FindOpenAiForCohort(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort)
        {
            return sail.Storages.GetRequired<IActivityInstanceStorage>()
                .ListByProcessInstance(kit, cohort.ProcessInstanceId)
                .Where(a => string.Equals(a.FissionCohortId, cohort.FissionCohortId, StringComparison.OrdinalIgnoreCase)
                            && string.IsNullOrEmpty(a.MainActInstanceId)
                            && (a.ActivityState == (short)ActivityStateEnum.Ready
                                || a.ActivityState == (short)ActivityStateEnum.Running))
                .OrderByDescending(a => a.CreatedDateTime)
                .FirstOrDefault();
        }

        // 一个批次不可跨表。启用白名单前已纳入的批次始终原表读写。
        public static string ResolveBatchTable(SailClient sail, SQLBuilder kit, string processId, string instanceId)
        {
            var router = sail.HotShard;
            if (router?.IsSharded(processId) == true &&
                sail.Storages.GetRequired<IFissionItemStorage>().ListByProcessInstance(kit, instanceId, router.DefaultFissionItemTable).Count > 0)
                return router.DefaultFissionItemTable;
            return ResolveItemTable(sail, processId);
        }

        public static string ResolveDecisionTable(SailClient sail, SQLBuilder kit, string processId, string instanceId)
        {
            var router = sail.HotShard;
            if (router == null) return "sf_fission_decision";
            return Same(ResolveBatchTable(sail, kit, processId, instanceId), router.DefaultFissionItemTable)
                ? router.DefaultFissionDecisionTable : router.ResolveFissionDecisionTable(processId);
        }

        public static FissionItemEntity FindItem(SailClient sail, SQLBuilder kit, string itemId)
        {
            var store = sail.Storages.GetRequired<IFissionItemStorage>();
            foreach (var table in sail.HotShard?.FissionItemLookupTables ?? new[] { "sf_fission_item" })
            {
                var item = store.GetById(kit, itemId, table);
                if (item != null) return item;
            }
            return null;
        }

        static string ResolveItemTable(SailClient sail, string processId)
            => sail.HotShard?.ResolveFissionItemTable(processId) ?? "sf_fission_item";

        static bool IsTerminal(string state) => IsTerminalState(state);

        static bool IsHandleable(FissionItemEntity item)
            => item != null && !IsTerminal(item.State) && !IsFrozenItem(item);

        static int Limit(SailClient sail, SQLBuilder kit, string id, string key, int fallback)
            => int.TryParse(GetVar(sail, kit, id, "sail.fissionMax" + key), out var value) ? value : fallback;

        static void SnapshotPolicy(SailClient sail, SQLBuilder kit, ProcessInstanceEntity pi, FlowCommandContext context)
        {
            if (pi == null)
                return;
            SaveVar(sail, kit, pi, "sail.fissionMaxGeneration", (context.FissionMaxGeneration ?? MaxGeneration).ToString());
            SaveVar(sail, kit, pi, "sail.fissionMaxLive", (context.FissionMaxLiveCohorts ?? MaxLiveCohorts).ToString());
            SaveVar(sail, kit, pi, "sail.fissionMaxItems", (context.FissionMaxItems ?? MaxItems).ToString());
            SaveVar(sail, kit, pi, VarJoinPolicy, NormalizePolicy(context?.FissionJoinPolicy, PolicyWaitAll));
            SaveVar(sail, kit, pi, VarThreshold, string.IsNullOrWhiteSpace(context?.FissionThreshold) ? "100%" : context.FissionThreshold.Trim());
            SaveVar(sail, kit, pi, VarLateItemArrival, NormalizeLate(context?.FissionLateItemArrival));
            SaveVar(sail, kit, pi, VarThresholdRemainder, NormalizeRemainder(context?.FissionThresholdRemainder));
            SaveVar(sail, kit, pi, VarReturnFuse, NormalizeReturnFuse(context?.FissionReturnFuse));
            SaveVar(sail, kit, pi, VarFuseSameActivity, context?.FissionFuseSameActivity == false ? "0" : "1");
            SaveVar(sail, kit, pi, VarJoinReleased, "0");
        }

        static FissionPolicy LoadPolicy(SailClient sail, SQLBuilder kit, string processInstanceId)
        {
            return new FissionPolicy
            {
                JoinPolicy = NormalizePolicy(GetVar(sail, kit, processInstanceId, VarJoinPolicy), PolicyWaitAll),
                Threshold = GetVar(sail, kit, processInstanceId, VarThreshold) ?? "100%",
                LateItemArrival = NormalizeLate(GetVar(sail, kit, processInstanceId, VarLateItemArrival)),
                ThresholdRemainder = NormalizeRemainder(GetVar(sail, kit, processInstanceId, VarThresholdRemainder)),
                ReturnFuse = NormalizeReturnFuse(GetVar(sail, kit, processInstanceId, VarReturnFuse)),
                FuseSameActivity = GetVar(sail, kit, processInstanceId, VarFuseSameActivity) != "0",
                JoinReleased = GetVar(sail, kit, processInstanceId, VarJoinReleased) == "1"
            };
        }

        static string NormalizePolicy(string raw, string fallback)
        {
            if (string.Equals(raw, PolicyPartialRelease, StringComparison.OrdinalIgnoreCase))
                return PolicyPartialRelease;
            if (string.Equals(raw, PolicyThreshold, StringComparison.OrdinalIgnoreCase))
                return PolicyThreshold;
            if (string.Equals(raw, PolicyWaitAll, StringComparison.OrdinalIgnoreCase))
                return PolicyWaitAll;
            return fallback;
        }

        static string NormalizeLate(string raw)
        {
            if (string.Equals(raw, LateReenter, StringComparison.OrdinalIgnoreCase))
                return LateReenter;
            if (string.Equals(raw, LateReject, StringComparison.OrdinalIgnoreCase))
                return LateReject;
            return LateCatchUpThenReenter;
        }

        static string NormalizeRemainder(string raw)
        {
            if (string.Equals(raw, RemainderWait, StringComparison.OrdinalIgnoreCase))
                return RemainderWait;
            return RemainderPartialRelease;
        }

        static string NormalizeReturnFuse(string raw)
        {
            if (string.Equals(raw, ReturnFuseNever, StringComparison.OrdinalIgnoreCase))
                return ReturnFuseNever;
            if (string.Equals(raw, ReturnFuseRejectIfGone, StringComparison.OrdinalIgnoreCase))
                return ReturnFuseRejectIfGone;
            return ReturnFuseAuto;
        }

        static void SaveVar(SailClient sail, SQLBuilder kit, ProcessInstanceEntity pi, string name, string value)
        {
            if (pi == null || string.IsNullOrWhiteSpace(name))
                return;
            sail.ManagerFactory.ProcessVariables.SaveVariable(kit, new ProcessVariableEntity
            {
                ProcessInstanceId = pi.ProcessInstanceId, ProcessId = pi.ProcessId, BizPK = pi.BizPK,
                VariableScope = ProcessVariableScopeEnum.Process.ToString(), Name = name, Value = value
            });
        }

        static string GetVar(SailClient sail, SQLBuilder kit, string processInstanceId, string name)
        {
            return sail.ManagerFactory.ProcessVariables.GetVariableByProcess(kit, processInstanceId, name)?.Value;
        }

        static bool HasPeerOpenOrHold(SailClient sail, SQLBuilder kit, FissionCohortEntity returning)
        {
            var ai = string.IsNullOrWhiteSpace(returning.ActivityInstanceId)
                ? null
                : sail.ManagerFactory.Activities.GetById(kit, returning.ActivityInstanceId);
            if (ai == null)
                return false;
            var peers = sail.Storages.GetRequired<IFissionCohortStorage>()
                .ListByProcessInstance(kit, returning.ProcessInstanceId)
                .Where(c => string.Equals(c.State, CohortLive, StringComparison.OrdinalIgnoreCase)
                            && !string.Equals(c.FissionCohortId, returning.FissionCohortId, StringComparison.OrdinalIgnoreCase));
            foreach (var peer in peers)
            {
                if (string.IsNullOrWhiteSpace(peer.ActivityInstanceId))
                    continue;
                var peerAi = sail.ManagerFactory.Activities.GetById(kit, peer.ActivityInstanceId);
                if (peerAi == null)
                    continue;
                var open = peerAi.ActivityState == (short)ActivityStateEnum.Ready
                           || peerAi.ActivityState == (short)ActivityStateEnum.Running
                           || peerAi.ActivityState == (short)ActivityStateEnum.Suspended
                           || peer.JoinHold == 1;
                if (CanAutoFuse(ai.ActivityId, peerAi.ActivityId, open) && Compatible(sail, kit, returning, ai, peer, peerAi))
                    return true;
            }
            return false;
        }

        static void CloseArrivingCohort(SailClient sail, SQLBuilder kit, ActivityInstanceEntity fromAi, FlowCommandContext context)
        {
            var store = sail.Storages.GetRequired<IFissionCohortStorage>();
            FissionCohortEntity cohort = null;
            if (fromAi != null && !string.IsNullOrWhiteSpace(fromAi.FissionCohortId))
                cohort = store.GetById(kit, fromAi.FissionCohortId);
            if ((cohort == null || !string.Equals(cohort.State, CohortLive, StringComparison.OrdinalIgnoreCase))
                && fromAi != null
                && !string.IsNullOrWhiteSpace(fromAi.ActivityInstanceId))
                cohort = store.GetByActivityInstance(kit, fromAi.ActivityInstanceId);
            if (cohort == null || !string.Equals(cohort.State, CohortLive, StringComparison.OrdinalIgnoreCase))
                return;
            var policy = LoadPolicy(sail, kit, cohort.ProcessInstanceId);
            if (Same(policy.JoinPolicy, PolicyPartialRelease) || (Same(policy.JoinPolicy, PolicyThreshold)
                && PendingAt(sail, kit, cohort.ProcessInstanceId, fromAi.ActivityId).Count > 0))
                MoveCohortForward(sail, kit, cohort, context, fromAi);
            cohort.State = CohortJoined;
            cohort.JoinHold = 0;
            cohort.UpdatedDateTime = sail.Clock.Now;
            store.Update(kit, cohort);
        }

        static int SplitVerbOrder(string verb)
        {
            if (string.Equals(verb, "Hold", StringComparison.OrdinalIgnoreCase))
                return 0;
            if (string.Equals(verb, "SendBack", StringComparison.OrdinalIgnoreCase))
                return 1;
            if (string.Equals(verb, "Reject", StringComparison.OrdinalIgnoreCase))
                return 2;
            if (string.Equals(verb, "Resend", StringComparison.OrdinalIgnoreCase))
                return 3;
            return 4;
        }

        static bool HasOpenLiveCohort(SailClient sail, SQLBuilder kit, string processInstanceId)
            => sail.Storages.GetRequired<IFissionCohortStorage>()
                .ListByProcessInstance(kit, processInstanceId)
                .Any(c => string.Equals(c.State, CohortLive, StringComparison.OrdinalIgnoreCase));

        static List<FissionChange> Describe(IEnumerable<FissionItemEntity> items, string verb,
            FissionCohortEntity cohort, IDictionary<string, FissionItemDecision> named = null)
            => items.Select(item =>
            {
                FissionItemDecision decision = null;
                named?.TryGetValue(item.FissionItemId, out decision);
                return new FissionChange
                {
                    ItemId = item.FissionItemId, ItemBizPK = item.ItemBizPK, Verb = verb,
                    CohortId = cohort.FissionCohortId, Opinion = decision?.Opinion,
                    TargetActivityId = decision?.SendBackTargetActivityId
                };
            }).ToList();

        static void FireItems(SailClient sail, SQLBuilder kit, FlowCommandContext context,
            ActivityInstanceEntity ai, FissionCohortEntity cohort, string verb, List<FissionChange> changes)
        {
            if (sail.CapabilityDispatcher == null || changes.Count == 0) return;
            EventFireTypeEnum evt;
            switch (verb)
            {
                case "Approve": evt = EventFireTypeEnum.OnItemConsent; break;
                case "SendBack": evt = EventFireTypeEnum.OnItemBackToModify; break;
                case "Reject": evt = EventFireTypeEnum.OnItemRejected; break;
                case "Released": evt = EventFireTypeEnum.OnItemReleased; break;
                default: return;
            }
            var hook = FlowCapabilityPipeline.BuildHookContext(sail, kit, context, cohort.ProcessInstanceId,
                ai, context?.TaskId, evt, context?.CommandOperation ?? FlowOperation.Run);
            hook.CohortId = cohort.FissionCohortId;
            hook.ItemIds = string.Join(",", changes.Select(x => x.ItemId));
            hook.FissionChanges = changes;
            FlowCapabilityPipeline.AfterSuccess(sail, kit, hook, evt);
        }

        static void FireSplitHook(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            ActivityInstanceEntity ai,
            FissionCohortEntity parent, FissionPackProgress before, List<FissionChange> changes)
        {
            if (sail?.CapabilityDispatcher == null)
                return;
            var hookCtx = FlowCapabilityPipeline.BuildHookContext(
                sail,
                kit,
                context,
                parent.ProcessInstanceId,
                ai,
                context?.TaskId,
                EventFireTypeEnum.OnFissionSplit,
                context?.CommandOperation ?? FlowOperation.Run);
            FillHookProgress(sail, kit, hookCtx, parent);
            hookCtx.ItemIds = string.Join(",", changes.Select(x => x.ItemId));
            hookCtx.FissionBeforeLiveCount = before.LiveCount;
            hookCtx.FissionBeforeCohortCount = before.LiveCohortCount;
            hookCtx.FissionChanges = changes;
            FlowCapabilityPipeline.AfterSuccess(sail, kit, hookCtx, EventFireTypeEnum.OnFissionSplit);
        }

        /// <summary>把裂变计数填进 Hook 上下文。</summary>
        public static void FillHookProgress(SailClient sail, SQLBuilder kit, FlowHookContext ctx, FissionCohortEntity cohort)
        {
            if (ctx == null || sail == null || kit == null || string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
                return;
            if (!IsFissionInstance(sail, kit, ctx.ProcessInstanceId))
                return;
            var progress = QueryPack(sail, kit, ctx.ProcessInstanceId);
            ctx.FissionRejectedCount = progress.RejectedCount;
            ctx.FissionLiveCount = progress.LiveCount;
            ctx.FissionArrivedCount = progress.ArrivedCount;
            ctx.FissionLiveCohortCount = progress.LiveCohortCount;
            if (cohort != null)
            {
                ctx.CohortId = cohort.FissionCohortId;
                ctx.FissionGeneration = cohort.Generation;
                ctx.ItemIds = string.Join(",", ListCohortItems(sail, kit, cohort).Select(x => x.FissionItemId));
            }
            else if (!string.IsNullOrWhiteSpace(ctx.CohortId))
            {
                var loaded = sail.Storages.GetRequired<IFissionCohortStorage>().GetById(kit, ctx.CohortId);
                if (loaded != null)
                    FillHookProgress(sail, kit, ctx, loaded);
            }
        }

        static bool Reject(WfExecutedResult result, string code, string message)
        {
            result.Status = WfExecutedStatus.Failed;
            result.ValidationCode = code;
            result.Message = message;
            return false;
        }

        static void CopyIfFailed(WfExecutedResult from, WfExecutedResult to)
        {
            if (from == null || from.Status == WfExecutedStatus.Success)
                return;
            to.Status = from.Status;
            to.Message = from.Message;
            to.ExceptionType = from.ExceptionType;
            to.ReasonCode = from.ReasonCode;
            to.ValidationCode = from.ValidationCode;
        }

        sealed class FissionPolicy
        {
            public string JoinPolicy;
            public string Threshold;
            public string LateItemArrival;
            public string ThresholdRemainder;
            public string ReturnFuse;
            public bool FuseSameActivity;
            public bool JoinReleased;
        }

        sealed class FissionPlan
        {
            public bool NeedsSplit;
            public string DefaultVerb;
            public Dictionary<string, FissionItemDecision> Named;
            public List<FissionGroup> Groups;
        }

        sealed class FissionGroup
        {
            public string Verb;
            public string SendBackTargetActivityId;
            public List<FissionItemEntity> Items = new List<FissionItemEntity>();
        }
    }
}
