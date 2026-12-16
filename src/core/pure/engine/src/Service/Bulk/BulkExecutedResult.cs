using System.Collections.Generic;
using System.Linq;

namespace sailflow.service
{
    /// <summary>办理壳逐条状态（与通知 Outcome 分簿，C28 袋 C）。</summary>
    public enum BulkItemStatus
    {
        /// <summary>办理成功。</summary>
        Success = 0,

        /// <summary>跳过（空入参等，未调 Lane）。</summary>
        Skip = 1,

        /// <summary>办理失败（含 Gate 拒绝、异常）。</summary>
        Failed = 2,
    }

    /// <summary>办理统一壳整批结果。</summary>
    public sealed class BulkExecutedResult
    {
        /// <summary>与入参下标对齐的逐条结果。</summary>
        public List<BulkItemResult> Items { get; init; } = new();

        /// <summary>成功条数。</summary>
        public int SuccessCount => Items?.Count(i => i.Status == BulkItemStatus.Success) ?? 0;

        /// <summary>失败条数。</summary>
        public int FailedCount => Items?.Count(i => i.Status == BulkItemStatus.Failed) ?? 0;

        /// <summary>跳过条数。</summary>
        public int SkipCount => Items?.Count(i => i.Status == BulkItemStatus.Skip) ?? 0;
    }

    /// <summary>办理壳单条结果；不嵌整份 <c>WfExecutedResult</c>。</summary>
    public sealed class BulkItemResult
    {
        /// <summary>入参下标。</summary>
        public int Index { get; init; }

        /// <summary>流程实例 Id。</summary>
        public string ProcessInstanceId { get; init; }

        /// <summary>待办 Id。</summary>
        public string TaskId { get; init; }

        /// <summary>办理状态。</summary>
        public BulkItemStatus Status { get; init; }

        /// <summary>短码（Gate ValidationCode / ReasonCode / 壳侧码）。</summary>
        public string ReasonCode { get; init; }

        /// <summary>说明。</summary>
        public string Message { get; init; }
    }
}
