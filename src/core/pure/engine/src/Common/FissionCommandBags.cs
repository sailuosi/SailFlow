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
    }
}
