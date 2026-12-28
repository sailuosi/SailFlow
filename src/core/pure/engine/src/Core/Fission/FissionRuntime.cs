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
    public static class FissionRuntime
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
                value = pct / 100.0;
                isFull = pct >= 100.0;
                return true;
            }
            if (!double.TryParse(s, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var count))
                return false;
            isRate = false;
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
            return arrived >= value;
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
            if (context?.FissionRequired == true && count == 0)
                return Reject(result, FissionReasonCodes.FissionItemsRequired, "裂变流程必须纳入明细列表。");
            if (count == 0)
                return true;
            if (count > MaxItems)
                return Reject(result, FissionReasonCodes.FissionLimitExceeded, "单批明细超过上限 " + MaxItems + "。");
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
                if (hasDecisions && HasMixedVerbs(decisions!))
                    return Reject(result, FissionReasonCodes.FissionNotEnabled, "未启用裂变，不能提交混合明细结论。");
                return true;
            }

            var cohort = ResolveCohort(sail, kit, ai, context);
            if (cohort == null || !string.Equals(cohort.State, CohortLive, StringComparison.OrdinalIgnoreCase))
                return Reject(result, FissionReasonCodes.FissionItemNotInCohort, "当前待办没有存活裂变群。");

            context!.CohortId = cohort.FissionCohortId;
            if (!hasDecisions)
                return true;

            var members = ListCohortItems(sail, kit, cohort);
            var byId = members.ToDictionary(x => x.FissionItemId, StringComparer.OrdinalIgnoreCase);
            var byPk = members
                .Where(x => !string.IsNullOrWhiteSpace(x.ItemBizPK))
                .ToDictionary(x => x.ItemBizPK, StringComparer.OrdinalIgnoreCase);

            foreach (var d in decisions!)
            {
                var item = ResolveDecisionItem(d, byId, byPk);
                if (item == null || IsTerminal(item.State) || IsFrozenItem(item))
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
                return false;
            var plan = BuildPlan(members, context?.ItemDecisions, defaultVerb, context);
            if (!plan.NeedsSplit)
            {
                WriteDecisions(sail, kit, context, cohort, plan.Named, defaultVerb);
                return false;
            }

            if ((cohort.Generation ?? 0) >= MaxGeneration)
            {
                Reject(result, FissionReasonCodes.FissionLimitExceeded, "裂变世代超过上限。");
                return true;
            }

            var liveCount = CountLiveCohorts(sail, kit, cohort.ProcessInstanceId);
            if (liveCount + plan.Groups.Count - 1 > MaxLiveCohorts)
            {
                Reject(result, FissionReasonCodes.FissionLimitExceeded, "同时存活群超过上限。");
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

            AttachOpenWorkItems(sail, kit, cohort);
            if (context?.FissionHoldContinue == true || ShouldHoldAfterApprove(sail, kit, cohort))
            {
                HoldCohort(sail, kit, cohort);
                if (ShouldHoldAfterApprove(sail, kit, cohort)
                    && !HasOpenWorkItem(sail, kit, cohort.ProcessInstanceId, ai?.ActivityId))
                    EnsureHoldToken(sail, kit, cohort, context);
            }
            else
            {
                MoveCohortForward(sail, kit, cohort);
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
            var table = ResolveItemTable(sail, cohort.ProcessId);
            foreach (var item in ListCohortItems(sail, kit, cohort))
            {
                if (!IsHandleable(item))
                    continue;
                item.State = StateReturned;
                item.Frozen = 0;
                item.UpdatedDateTime = now;
                itemStore.Update(kit, item, table);
            }

            cohort.Direction = DirBackward;
            cohort.JoinHold = 0;
            cohort.BackSrcActInstanceId = fromAi?.ActivityInstanceId;
            cohort.UpdatedDateTime = now;
            var target = FindOpenAiForCohort(sail, kit, cohort) ?? FindNewestOpenWorkItem(sail, kit, cohort.ProcessInstanceId);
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
            var table = ResolveItemTable(sail, cohort.ProcessId);
            foreach (var item in ListCohortItems(sail, kit, cohort))
            {
                if (IsTerminal(item.State))
                    continue;
                item.State = StateInPack;
                item.UpdatedDateTime = now;
                itemStore.Update(kit, item, table);
            }

            cohort.Direction = DirForward;
            cohort.UpdatedDateTime = now;
            var arrived = FindNewestOpenWorkItem(sail, kit, cohort.ProcessInstanceId, preferActivityId: null, excludeAi: fromAi?.ActivityInstanceId);
            if (arrived != null)
                cohort.ActivityInstanceId = arrived.ActivityInstanceId;
            sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, cohort);

            if (!TryFuseAfterArrival(sail, kit, cohort, context, result))
                throw new WorkflowException(result.Message ?? "裂变回归熔合被拒绝。");
            AttachOpenWorkItems(sail, kit, ReloadCohort(sail, kit, cohort.FissionCohortId) ?? cohort);
        }

        /// <summary>部分驳回：明细出列。存活集空则返回 false，交给现行驳回终态。</summary>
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

            var members = ListCohortItems(sail, kit, cohort).Where(x => IsHandleable(x)).ToList();
            var plan = BuildPlan(members, context?.ItemDecisions, "Reject", context);
            var rejectIds = plan.Groups
                .Where(g => string.Equals(g.Verb, "Reject", StringComparison.OrdinalIgnoreCase))
                .SelectMany(g => g.Items)
                .Select(x => x.FissionItemId)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (rejectIds.Count == 0)
                rejectIds = members.Select(x => x.FissionItemId).ToHashSet(StringComparer.OrdinalIgnoreCase);

            var liveAfter = CountLiveItems(sail, kit, cohort.ProcessInstanceId) - rejectIds.Count;
            if (liveAfter <= 0)
                return false;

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

            if (IsFissionInstance(sail, kit, piId))
            {
                CloseArrivingCohort(sail, kit, forward.FromActivityInstance);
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
                .ListByProcessInstance(kit, processInstanceId, ResolveItemTable(sail, pi?.ProcessId));
            var cohorts = sail.Storages.GetRequired<IFissionCohortStorage>().ListByProcessInstance(kit, processInstanceId);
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
            var table = ResolveItemTable(sail, processId);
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

        /// <summary>撤回成功后把明细收回当前活群。</summary>
        public static void AfterWithdraw(SailClient sail, SQLBuilder kit, FlowCommandContext context, WfExecutedResult result)
        {
            if (result?.Status != WfExecutedStatus.Success)
                return;
            var piId = context?.ProcessInstanceId;
            if (!IsFissionInstance(sail, kit, piId))
                return;

            var childHandled = sail.Storages.GetRequired<IFissionCohortStorage>()
                .ListByProcessInstance(kit, piId!)
                .Where(c => string.Equals(c.State, CohortLive, StringComparison.OrdinalIgnoreCase)
                            && !string.IsNullOrWhiteSpace(c.ParentId))
                .Any(c => CohortHasCompletedTask(sail, kit, c));
            if (childHandled)
            {
                result.Status = WfExecutedStatus.Failed;
                result.Message = "裂变子群已办理，不能撤回。";
                result.ValidationCode = FissionReasonCodes.FissionItemNotInCohort;
                return;
            }

            var open = FindNewestOpenWorkItem(sail, kit, piId!);
            if (open == null)
                return;
            var live = sail.Storages.GetRequired<IFissionCohortStorage>()
                .ListByProcessInstance(kit, piId!)
                .Where(c => string.Equals(c.State, CohortLive, StringComparison.OrdinalIgnoreCase))
                .ToList();
            var root = live.OrderBy(c => c.Generation ?? 0).FirstOrDefault() ?? live.FirstOrDefault();
            if (root == null)
                return;

            var table = ResolveItemTable(sail, root.ProcessId);
            var itemStore = sail.Storages.GetRequired<IFissionItemStorage>();
            var now = sail.Clock.Now;
            foreach (var item in itemStore.ListByProcessInstance(kit, piId!, table))
            {
                if (IsTerminal(item.State))
                    continue;
                item.FissionCohortId = root.FissionCohortId;
                item.State = StateInPack;
                item.Frozen = 0;
                item.UpdatedDateTime = now;
                itemStore.Update(kit, item, table);
            }
            foreach (var cohort in live)
            {
                if (string.Equals(cohort.FissionCohortId, root.FissionCohortId, StringComparison.OrdinalIgnoreCase))
                    continue;
                cohort.State = CohortCancelled;
                cohort.UpdatedDateTime = now;
                sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, cohort);
            }
            root.State = CohortLive;
            root.JoinHold = 0;
            root.Direction = DirForward;
            root.ActivityInstanceId = open.ActivityInstanceId;
            RefreshCount(sail, kit, root);
            open.FissionCohortId = root.FissionCohortId;
            sail.Storages.GetRequired<IActivityInstanceStorage>().Update(kit, open);
        }

        public static bool IsFissionInstance(SailClient sail, SQLBuilder kit, string processInstanceId)
        {
            if (sail == null || kit == null || string.IsNullOrWhiteSpace(processInstanceId))
                return false;
            if (!sail.Storages.TryGet<IFissionItemStorage>(out var store) || store == null)
                return false;
            try
            {
                var pi = sail.ManagerFactory.ProcessInstances.GetById(kit, processInstanceId);
                var table = ResolveItemTable(sail, pi?.ProcessId);
                return store.ListByProcessInstance(kit, processInstanceId, table).Count > 0;
            }
            catch
            {
                return false;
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
            WriteDecisions(sail, kit, context, parent, plan.Named, plan.DefaultVerb);
            var now = sail.Clock.Now;
            parent.State = CohortJoined;
            parent.UpdatedDateTime = now;
            sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, parent);

            FissionCohortEntity holdChild = null;
            // 先落 Hold / 退回 / 驳回，再通过：通过子群若先到 End，退回群尚未建出会把整包办结
            foreach (var group in plan.Groups.OrderBy(g => SplitVerbOrder(g.Verb)))
            {
                var child = CreateChildCohort(sail, kit, parent, group, now);
                ReassignItems(sail, kit, child, group.Items, group.Verb, now);

                if (string.Equals(group.Verb, "Hold", StringComparison.OrdinalIgnoreCase))
                {
                    holdChild = child;
                    child.ActivityInstanceId = ai.ActivityInstanceId;
                    child.Direction = DirHold;
                    sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, child);
                    ai.FissionCohortId = child.FissionCohortId;
                    sail.Storages.GetRequired<IActivityInstanceStorage>().Update(kit, ai);
                    continue;
                }

                var tokenAi = CloneAiWithTasks(sail, kit, ai, context, child.FissionCohortId);
                child.ActivityInstanceId = tokenAi.ActivityInstanceId;
                sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, child);

                var nested = CloneCommand(context, tokenAi, child.FissionCohortId);
                nested.TaskId = FirstOpenTaskId(sail, kit, tokenAi);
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
                    AfterUniformApprove(sail, kit, nested, tokenAi, run);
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
                    ApplySendBackTarget(nested, group.SendBackTargetActivityId, context);
                    var back = new SendBackLane(sail, kit, nested).Execute();
                    if (back == null || back.Status != WfExecutedStatus.Success)
                    {
                        CopyIfFailed(back, result);
                        throw new WorkflowException(back?.Message ?? "裂变退回子群办理失败。");
                    }
                    AfterSendBack(sail, kit, nested, tokenAi, back);
                }
                else if (string.Equals(group.Verb, "Reject", StringComparison.OrdinalIgnoreCase))
                {
                    ApplyRejectItems(sail, kit, context, child, group.Items);
                    CloseCohort(sail, kit, child, CohortRejected, tokenAi);
                }
            }

            if (holdChild == null)
            {
                CloseOpenTasks(sail, kit, ai, context);
                sail.ManagerFactory.Activities.Complete(kit, ai.ActivityInstanceId, context);
            }

            result.Status = WfExecutedStatus.Success;
            result.Message = "Fission split.";
            TryReleaseJoin(sail, kit, context, parent.ProcessInstanceId, result);
            EnsureJoinHoldTokens(sail, kit, parent.ProcessInstanceId, context);
            StampFinishOutcome(sail, kit, parent.ProcessInstanceId, result);
            FireSplitHook(sail, kit, context, ai, parent);
        }

        static bool ShouldHoldAfterApprove(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort)
        {
            var policy = LoadPolicy(sail, kit, cohort.ProcessInstanceId);
            if (string.Equals(policy.JoinPolicy, PolicyPartialRelease, StringComparison.OrdinalIgnoreCase))
                return false;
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
            var live = CountLiveItems(sail, kit, processInstanceId);
            if (live <= 0)
                return;
            var arrived = CountArrivedItems(sail, kit, processInstanceId);
            var policy = LoadPolicy(sail, kit, processInstanceId);
            if (!IsJoinReleasable(policy.JoinPolicy, policy.Threshold, policy.ThresholdRemainder, policy.JoinReleased, arrived, live))
                return;

            var holds = sail.Storages.GetRequired<IFissionCohortStorage>()
                .ListByProcessInstance(kit, processInstanceId)
                .Where(c => string.Equals(c.State, CohortLive, StringComparison.OrdinalIgnoreCase)
                            && c.JoinHold == 1)
                .ToList();
            if (holds.Count == 0)
                return;

            var lead = holds[0];
            var ai = string.IsNullOrWhiteSpace(lead.ActivityInstanceId)
                ? null
                : sail.ManagerFactory.Activities.GetById(kit, lead.ActivityInstanceId);
            if (ai == null)
                return;

            foreach (var extra in holds.Skip(1))
                FuseInto(sail, kit, extra, lead);

            var table = ResolveItemTable(sail, lead.ProcessId);
            var itemStore = sail.Storages.GetRequired<IFissionItemStorage>();
            var now = sail.Clock.Now;
            var released = !string.Equals(policy.JoinPolicy, PolicyWaitAll, StringComparison.OrdinalIgnoreCase);
            foreach (var item in itemStore.ListByProcessInstance(kit, processInstanceId, table))
            {
                if (!string.Equals(item.State, StatePassedHold, StringComparison.OrdinalIgnoreCase))
                    continue;
                item.State = released ? StateReleased : StateInPack;
                item.Frozen = 0;
                item.FissionCohortId = lead.FissionCohortId;
                item.UpdatedDateTime = now;
                itemStore.Update(kit, item, table);
            }

            lead.JoinHold = 0;
            lead.Direction = DirForward;
            RefreshCount(sail, kit, lead);
            SaveVar(sail, kit, sail.ManagerFactory.ProcessInstances.GetById(kit, processInstanceId), VarJoinReleased, "1");

            ai = sail.ManagerFactory.Activities.GetById(kit, ai.ActivityInstanceId) ?? ai;
            CloseOpenTasks(sail, kit, ai, context);
            if (ai.ActivityState != (short)ActivityStateEnum.Completed)
                sail.ManagerFactory.Activities.Complete(kit, ai.ActivityInstanceId, context);
            ai = sail.ManagerFactory.Activities.GetById(kit, ai.ActivityInstanceId) ?? ai;
            ai.ActivityState = (short)ActivityStateEnum.Completed;

            var releaseCtx = CloneCommand(context, ai, lead.FissionCohortId);
            releaseCtx.FissionSplitNested = true;
            releaseCtx.FissionHoldContinue = false;
            using (FlowCommandAmbient.Push(releaseCtx))
                ContinueHeldActivity(sail, kit, ai, releaseCtx);
            AttachOpenWorkItems(sail, kit, lead);
            StampFinishOutcome(sail, kit, processInstanceId, result);
        }

        static void ContinueHeldActivity(SailClient sail, SQLBuilder kit, ActivityInstanceEntity ai, FlowCommandContext context)
        {
            var processInstance = sail.ManagerFactory.ProcessInstances.GetById(kit, ai.ProcessInstanceId);
            var processModel = sail.ProcessModelFactory.CreateByProcess(kit, processInstance.ProcessId, processInstance.Version);
            var resource = sail.RuntimeFactory.CreateActivityResource(
                context,
                context?.NextActivityPerformers,
                context?.Conditions);
            var forward = ActivityForwardContext.CreateRunningContextByActivity(
                ai, processModel, resource, false, kit, sail);
            var created = sail.MediatorFactory.CreateNodeMediator(forward, kit);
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
            WfExecutedResult result)
        {
            var policy = LoadPolicy(sail, kit, returning.ProcessInstanceId);
            if (!policy.FuseSameActivity
                || string.Equals(policy.ReturnFuse, ReturnFuseNever, StringComparison.OrdinalIgnoreCase)
                || string.Equals(policy.LateItemArrival, LateReenter, StringComparison.OrdinalIgnoreCase))
                return true;

            var fused = TryFuse(sail, kit, returning);
            if (fused)
                return true;

            var late = policy.JoinReleased
                       || string.Equals(policy.JoinPolicy, PolicyPartialRelease, StringComparison.OrdinalIgnoreCase);
            if (late && string.Equals(policy.LateItemArrival, LateReject, StringComparison.OrdinalIgnoreCase)
                && !HasPeerOpenOrHold(sail, kit, returning))
            {
                return Reject(result, FissionReasonCodes.FissionLateItemRejected, "主群已离开，迟到明细按策略拒绝再入。");
            }
            if (string.Equals(policy.ReturnFuse, ReturnFuseRejectIfGone, StringComparison.OrdinalIgnoreCase)
                && !HasPeerOpenOrHold(sail, kit, returning)
                && string.Equals(returning.Direction, DirForward, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(returning.BackSrcActInstanceId))
            {
                return Reject(result, FissionReasonCodes.FissionLateItemRejected, "回归目标岗主群已离开，按策略拒绝熔合。");
            }
            return true;
        }

        static bool TryFuse(SailClient sail, SQLBuilder kit, FissionCohortEntity returning)
        {
            var ai = string.IsNullOrWhiteSpace(returning.ActivityInstanceId)
                ? null
                : sail.ManagerFactory.Activities.GetById(kit, returning.ActivityInstanceId);
            if (ai == null)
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
                if (!CanAutoFuse(ai.ActivityId, peerAi.ActivityId, open))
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
            var table = ResolveItemTable(sail, into.ProcessId);
            var itemStore = sail.Storages.GetRequired<IFissionItemStorage>();
            foreach (var item in ListCohortItems(sail, kit, from))
            {
                item.FissionCohortId = into.FissionCohortId;
                if (string.Equals(item.State, StateReturned, StringComparison.OrdinalIgnoreCase))
                    item.State = StateInPack;
                item.UpdatedDateTime = now;
                itemStore.Update(kit, item, table);
            }

            if (!string.IsNullOrWhiteSpace(from.ActivityInstanceId)
                && !string.Equals(from.ActivityInstanceId, into.ActivityInstanceId, StringComparison.OrdinalIgnoreCase))
            {
                var fromAi = sail.ManagerFactory.Activities.GetById(kit, from.ActivityInstanceId);
                if (fromAi != null)
                    CloseOpenTasks(sail, kit, fromAi, FlowCommandAmbient.Current);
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
            var table = ResolveItemTable(sail, cohort.ProcessId);
            var store = sail.Storages.GetRequired<IFissionItemStorage>();
            var now = sail.Clock.Now;
            foreach (var item in ListCohortItems(sail, kit, cohort))
            {
                if (!string.Equals(item.State, StatePassedHold, StringComparison.OrdinalIgnoreCase)
                    && item.Frozen != 1)
                    continue;
                item.Frozen = 1;
                item.UpdatedDateTime = now;
                store.Update(kit, item, table);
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
            var table = ResolveItemTable(sail, cohort.ProcessId);
            var store = sail.Storages.GetRequired<IFissionItemStorage>();
            foreach (var item in ListCohortItems(sail, kit, cohort))
            {
                if (IsTerminal(item.State))
                    continue;
                item.State = StatePassedHold;
                item.Frozen = 1;
                item.UpdatedDateTime = now;
                store.Update(kit, item, table);
            }
            cohort.JoinHold = 1;
            cohort.Direction = DirHold;
            cohort.UpdatedDateTime = now;
            sail.Storages.GetRequired<IFissionCohortStorage>().Update(kit, cohort);
        }

        static void MoveCohortForward(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort)
        {
            cohort.JoinHold = 0;
            cohort.Direction = DirForward;
            AttachOpenWorkItems(sail, kit, cohort);
            var now = sail.Clock.Now;
            var table = ResolveItemTable(sail, cohort.ProcessId);
            var store = sail.Storages.GetRequired<IFissionItemStorage>();
            var policy = LoadPolicy(sail, kit, cohort.ProcessInstanceId);
            var released = string.Equals(policy.JoinPolicy, PolicyPartialRelease, StringComparison.OrdinalIgnoreCase)
                           || (policy.JoinReleased
                               && string.Equals(policy.JoinPolicy, PolicyThreshold, StringComparison.OrdinalIgnoreCase)
                               && !string.Equals(policy.ThresholdRemainder, RemainderWait, StringComparison.OrdinalIgnoreCase));
            foreach (var item in ListCohortItems(sail, kit, cohort))
            {
                if (IsTerminal(item.State))
                    continue;
                item.State = released ? StateReleased : StateInPack;
                item.Frozen = 0;
                item.UpdatedDateTime = now;
                store.Update(kit, item, table);
            }
            if (released)
                SaveVar(sail, kit, sail.ManagerFactory.ProcessInstances.GetById(kit, cohort.ProcessInstanceId), VarJoinReleased, "1");
        }

        static void AttachOpenWorkItems(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort)
        {
            var open = FindNewestOpenWorkItem(sail, kit, cohort.ProcessInstanceId);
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
            var table = ResolveItemTable(sail, pi.ProcessId);
            var items = sail.Storages.GetRequired<IFissionItemStorage>().ListByProcessInstance(kit, processInstanceId, table);
            if (!items.Any(x => string.Equals(x.State, StateRejected, StringComparison.OrdinalIgnoreCase)))
                return;
            result.FinishOutcome = FinishPartial;
            try
            {
                sail.ManagerFactory.ProcessVariables.SaveVariable(kit, new ProcessVariableEntity
                {
                    ProcessInstanceId = processInstanceId,
                    ProcessId = pi.ProcessId,
                    BizPK = pi.BizPK,
                    VariableScope = ProcessVariableScopeEnum.Process.ToString(),
                    Name = FinishOutcomeVar,
                    Value = FinishPartial
                });
            }
            catch
            {
                // 变量写入失败不阻断办结
            }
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
                    target = decision.SendBackTargetActivityId;
                }
                else if (unnamedHold)
                {
                    verb = "Hold";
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

            var verbs = groups.Values.Select(g => g.Verb).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var needsSplit = groups.Count > 1 || verbs.Any(v => string.Equals(v, "Hold", StringComparison.OrdinalIgnoreCase) && members.Count > groups.Values.First().Items.Count);
            if (groups.Count == 1 && !string.Equals(groups.Values.First().Verb, "Hold", StringComparison.OrdinalIgnoreCase))
                needsSplit = false;
            if (groups.Count == 1 && string.Equals(groups.Values.First().Verb, "Hold", StringComparison.OrdinalIgnoreCase))
                needsSplit = false;

            return new FissionPlan
            {
                NeedsSplit = needsSplit,
                DefaultVerb = defaultVerb,
                Named = named,
                Groups = groups.Values.ToList()
            };
        }

        static bool HasMixedVerbs(IList<FissionItemDecision> decisions)
        {
            var verbs = decisions
                .Select(d => NormalizeVerb(d.Verb, "Approve"))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            return verbs.Count > 1;
        }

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
            var table = ResolveItemTable(sail, child.ProcessId);
            var store = sail.Storages.GetRequired<IFissionItemStorage>();
            foreach (var item in items)
            {
                item.FissionCohortId = child.FissionCohortId;
                item.Generation = child.Generation;
                item.UpdatedDateTime = now;
                if (string.Equals(verb, "Hold", StringComparison.OrdinalIgnoreCase))
                    item.State = StateInPack;
                store.Update(kit, item, table);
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
            var table = ResolveItemTable(sail, cohort.ProcessId);
            var store = sail.Storages.GetRequired<IFissionItemStorage>();
            foreach (var item in items)
            {
                item.State = StateRejected;
                item.Frozen = 1;
                item.UpdatedDateTime = now;
                store.Update(kit, item, table);
            }
            WriteDecisions(
                sail,
                kit,
                context,
                cohort,
                items.ToDictionary(
                    x => x.FissionItemId,
                    x => new FissionItemDecision { ItemId = x.FissionItemId, Verb = "Reject" },
                    StringComparer.OrdinalIgnoreCase),
                "Reject");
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
                try
                {
                    sail.ManagerFactory.Activities.Complete(kit, ai.ActivityInstanceId, FlowCommandAmbient.Current);
                }
                catch
                {
                    // 已离开的活动忽略
                }
            }
        }

        static ActivityInstanceEntity CloneAiWithTasks(
            SailClient sail,
            SQLBuilder kit,
            ActivityInstanceEntity source,
            FlowCommandContext context,
            string cohortId)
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

            var tasks = sail.ManagerFactory.Tasks.GetTaskListByActivity(kit, source.ProcessInstanceId, source.ActivityInstanceId);
            var performers = new PerformerList();
            foreach (var task in tasks)
            {
                if (string.IsNullOrWhiteSpace(task.SignId))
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
                try
                {
                    sail.ManagerFactory.Tasks.Complete(kit, task.TaskId, context ?? new FlowCommandContext());
                }
                catch
                {
                    // 关闭失败不阻断裂变收口
                }
            }
        }

        static void WriteDecisions(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            FissionCohortEntity cohort,
            IDictionary<string, FissionItemDecision> named,
            string defaultVerb)
        {
            if (!sail.Storages.TryGet<IFissionDecisionStorage>(out var store) || store == null)
                return;
            var table = sail.HotShard?.ResolveFissionDecisionTable(cohort.ProcessId);
            var now = sail.Clock.Now;
            var members = ListCohortItems(sail, kit, cohort);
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
                    Verb = NormalizeVerb(decision?.Verb, defaultVerb),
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

        static string FirstOpenTaskId(SailClient sail, SQLBuilder kit, ActivityInstanceEntity ai)
        {
            var tasks = sail.ManagerFactory.Tasks.GetTaskListByActivity(kit, ai.ProcessInstanceId, ai.ActivityInstanceId);
            return tasks.FirstOrDefault(t =>
                    t.TaskState == (short)TaskStateEnum.Waiting
                    || t.TaskState == (short)TaskStateEnum.Reading)
                ?.TaskId;
        }

        static void ApplySendBackTarget(FlowCommandContext nested, string targetActivityId, FlowCommandContext original)
        {
            var people = CollectPerformers(original?.NextActivityPerformers, targetActivityId);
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

        static FissionCohortEntity ResolveCohort(
            SailClient sail,
            SQLBuilder kit,
            ActivityInstanceEntity ai,
            FlowCommandContext context)
        {
            var store = sail.Storages.GetRequired<IFissionCohortStorage>();
            if (!string.IsNullOrWhiteSpace(context?.CohortId))
            {
                var byCtx = store.GetById(kit, context.CohortId);
                if (byCtx != null)
                    return byCtx;
            }
            if (!string.IsNullOrWhiteSpace(ai?.FissionCohortId))
                return store.GetById(kit, ai.FissionCohortId);
            if (!string.IsNullOrWhiteSpace(ai?.ActivityInstanceId))
                return store.GetByActivityInstance(kit, ai.ActivityInstanceId);
            return null;
        }

        static FissionCohortEntity ReloadCohort(SailClient sail, SQLBuilder kit, string cohortId)
            => sail.Storages.GetRequired<IFissionCohortStorage>().GetById(kit, cohortId);

        static IList<FissionItemEntity> ListCohortItems(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort)
        {
            var table = ResolveItemTable(sail, cohort.ProcessId);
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
                .ListByProcessInstance(kit, processInstanceId, ResolveItemTable(sail, pi?.ProcessId));
            return JoinLiveCountOf(liveItems);
        }

        static int CountArrivedItems(SailClient sail, SQLBuilder kit, string processInstanceId)
        {
            var pi = sail.ManagerFactory.ProcessInstances.GetById(kit, processInstanceId);
            var arrivedItems = sail.Storages.GetRequired<IFissionItemStorage>()
                .ListByProcessInstance(kit, processInstanceId, ResolveItemTable(sail, pi?.ProcessId));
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

        static bool CohortHasCompletedTask(SailClient sail, SQLBuilder kit, FissionCohortEntity cohort)
        {
            if (string.IsNullOrWhiteSpace(cohort.ActivityInstanceId))
                return false;
            var tasks = sail.ManagerFactory.Tasks.GetTaskListByActivity(kit, cohort.ProcessInstanceId, cohort.ActivityInstanceId);
            return tasks.Any(t => t.TaskState == (short)TaskStateEnum.Completed);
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
            string excludeAi = null)
        {
            var list = sail.Storages.GetRequired<IActivityInstanceStorage>()
                .ListByProcessInstance(kit, processInstanceId)
                .Where(a => a.WorkItemType == (short)WorkItemTypeEnum.IsWorkItem
                            && (a.ActivityState == (short)ActivityStateEnum.Ready
                                || a.ActivityState == (short)ActivityStateEnum.Running
                                || a.ActivityState == (short)ActivityStateEnum.Suspended)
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
                            && (a.ActivityState == (short)ActivityStateEnum.Ready
                                || a.ActivityState == (short)ActivityStateEnum.Running))
                .OrderByDescending(a => a.CreatedDateTime)
                .FirstOrDefault();
        }

        static string ResolveItemTable(SailClient sail, string processId)
            => sail.HotShard?.ResolveFissionItemTable(processId) ?? "sf_fission_item";

        static bool IsTerminal(string state) => IsTerminalState(state);

        static bool IsHandleable(FissionItemEntity item)
            => item != null && !IsTerminal(item.State) && !IsFrozenItem(item);

        static void SnapshotPolicy(SailClient sail, SQLBuilder kit, ProcessInstanceEntity pi, FlowCommandContext context)
        {
            if (pi == null)
                return;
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
            try
            {
                sail.ManagerFactory.ProcessVariables.SaveVariable(kit, new ProcessVariableEntity
                {
                    ProcessInstanceId = pi.ProcessInstanceId,
                    ProcessId = pi.ProcessId,
                    BizPK = pi.BizPK,
                    VariableScope = ProcessVariableScopeEnum.Process.ToString(),
                    Name = name,
                    Value = value
                });
            }
            catch
            {
                // 变量写入失败不阻断裂变主路径
            }
        }

        static string GetVar(SailClient sail, SQLBuilder kit, string processInstanceId, string name)
        {
            try
            {
                return sail.ManagerFactory.ProcessVariables.GetVariableByProcess(kit, processInstanceId, name)?.Value;
            }
            catch
            {
                return null;
            }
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
                if (CanAutoFuse(ai.ActivityId, peerAi.ActivityId, open))
                    return true;
            }
            return false;
        }

        static void CloseArrivingCohort(SailClient sail, SQLBuilder kit, ActivityInstanceEntity fromAi)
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

        static void FireSplitHook(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            ActivityInstanceEntity ai,
            FissionCohortEntity parent)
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
