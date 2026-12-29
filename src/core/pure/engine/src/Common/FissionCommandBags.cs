using System.Collections.Generic;

namespace sailflow.utils
{
    /// <summary>发起纳入的一条明细。</summary>
    public class FissionItemInput
    {
        /// <summary>行业务主键，回写与对账用。</summary>
        public string ItemBizPK { get; set; }

        /// <summary>行业务编码，展示用。</summary>
        public string ItemBizCode { get; set; }

        /// <summary>行标题，展示用。</summary>
        public string Title { get; set; }
    }

    /// <summary>办理时一条明细结论。</summary>
    public class FissionItemDecision
    {
        /// <summary>引擎明细 Id。</summary>
        public string ItemId { get; set; }

        /// <summary>行业务主键；ItemId 空时按此匹配本群明细。</summary>
        public string ItemBizPK { get; set; }

        /// <summary>Approve / SendBack / Reject / Hold / Resend。</summary>
        public string Verb { get; set; }

        /// <summary>退回落点活动定义 Id；空则沿用本次命令的退回目标。</summary>
        public string SendBackTargetActivityId { get; set; }

        /// <summary>行级意见。</summary>
        public string Opinion { get; set; }
    }

    /// <summary>同事务行事件快照，群号为执行结论时的子群。</summary>
    public sealed class FissionChange
    {
        public string ItemId { get; set; }
        public string ItemBizPK { get; set; }
        public string CohortId { get; set; }
        public string Verb { get; set; }
        public string Opinion { get; set; }
        public string TargetActivityId { get; set; }
    }

    /// <summary>裂变失败原因码。</summary>
    public static class FissionReasonCodes
    {
        /// <summary>未启用裂变却提交混合明细结论。</summary>
        public const string FissionNotEnabled = "FissionNotEnabled";

        /// <summary>明细不属于本群或已终态。</summary>
        public const string FissionItemNotInCohort = "FissionItemNotInCohort";

        /// <summary>超过单批 / 活群 / 世代上限。</summary>
        public const string FissionLimitExceeded = "FissionLimitExceeded";

        /// <summary>fissionRequired 且发起未带明细。</summary>
        public const string FissionItemsRequired = "FissionItemsRequired";

        /// <summary>行业务主键重复或为空。</summary>
        public const string FissionItemBizPkInvalid = "FissionItemBizPkInvalid";

        /// <summary>迟到明细按策略拒绝再入。</summary>
        public const string FissionLateItemRejected = "FissionLateItemRejected";
    }

    /// <summary>批次进度与运维上限快照。</summary>
    public sealed class FissionPackProgress
    {
        /// <summary>存活明细（非驳回 / 作废）。</summary>
        public int MaxItems { get; set; }
        public int LiveCount { get; set; }

        /// <summary>已到汇聚等待的明细。</summary>
        public int ArrivedCount { get; set; }

        /// <summary>已先放行进入下游的明细。</summary>
        public int ReleasedCount { get; set; }

        /// <summary>回改中的明细。</summary>
        public int ReturnedCount { get; set; }

        /// <summary>已驳回明细。</summary>
        public int RejectedCount { get; set; }

        /// <summary>预留：走完 End 侧的明细。现行 End 收口不改明细态。</summary>
        public string FinishOutcome { get; set; }

        public int FinishedCount { get; set; }

        /// <summary>当前存活群数。</summary>
        public int LiveCohortCount { get; set; }

        /// <summary>当前最大裂变世代。</summary>
        public int MaxGeneration { get; set; }

        /// <summary>同时存活群上限。</summary>
        public int MaxLiveCohorts { get; set; }

        /// <summary>裂变世代上限。</summary>
        public int MaxGenerationLimit { get; set; }

        /// <summary>本实例汇聚策略。</summary>
        public string JoinPolicy { get; set; }
    }
}
