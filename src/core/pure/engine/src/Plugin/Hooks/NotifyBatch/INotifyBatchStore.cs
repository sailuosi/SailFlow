using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace sailflow.hooks
{
    /// <summary>
    /// 批档通知可选硬化存储（C29）：只落盘/取出/结案确认，不调 <c>NotifyAsync</c>。
    /// 组批与 Outcome 仍在 Client 池；不挂则纯内存。
    /// </summary>
    public interface INotifyBatchStore
    {
        /// <summary>持久化入队（与内存池并行；BestEffort 失败只记日志）。</summary>
        Task EnqueueAsync(List<NotifyBatchStoreItem> items, CancellationToken ct);

        /// <summary>冷启动/回收后取出待处理项（供池灌入内存车道）。</summary>
        Task<List<NotifyBatchStoreItem>> DequeueAsync(int maxCount, CancellationToken ct);

        /// <summary>批档通知结案确认（Success / Permanent 后调用；Retryable 前不调）。</summary>
        Task CompleteAsync(string batchToken, CancellationToken ct);

        /// <summary>可选：冷启动回收未完成租约；返回回收条数。</summary>
        Task<int> RecoverAsync(CancellationToken ct);
    }

    /// <summary>硬化存储条目。</summary>
    public sealed class NotifyBatchStoreItem
    {
        /// <summary>条目令牌；结案用。</summary>
        public string Token { get; init; }

        /// <summary>通知上下文。</summary>
        public TaskNotifyContext Context { get; init; }

        /// <summary>入队时间。</summary>
        public DateTimeOffset EnqueuedAt { get; init; }

        /// <summary>批档 Notifier 名。</summary>
        public string NotifierName { get; init; }
    }
}
