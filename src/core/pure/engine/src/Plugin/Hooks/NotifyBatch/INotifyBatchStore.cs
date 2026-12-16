using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace sailflow.hooks
{
    /// <summary>
    /// 批档通知可选硬化存储（C29）：只落盘/取出/结案确认，不调 <c>NotifyAsync</c>。
    /// 组批与 Outcome 仍在 Client 池；不挂则纯内存。
    /// <para>
    /// 契约：<see cref="DequeueAsync"/> = <b>认领（Claim）</b>——条目进入 Processing，
    /// 未 <see cref="CompleteAsync"/> 前须能被 <see cref="RecoverAsync"/> 放回 Pending；
    /// <see cref="CompleteAsync"/> 为终态；迟到的 <see cref="EnqueueAsync"/> 遇已 Complete 的 token 应忽略。
    /// </para>
    /// </summary>
    public interface INotifyBatchStore
    {
        /// <summary>
        /// 持久化入队（与内存池并行；BestEffort 失败只记日志）。
        /// 若 token 已 Complete，应忽略（防火忘 Complete 早于迟到 Enqueue）。
        /// </summary>
        Task EnqueueAsync(List<NotifyBatchStoreItem> items, CancellationToken ct);

        /// <summary>
        /// 认领待处理项：Pending → Processing；未 Complete 前崩溃时由
        /// <see cref="RecoverAsync"/> 放回 Pending，供池灌入内存车道。
        /// </summary>
        Task<List<NotifyBatchStoreItem>> DequeueAsync(int maxCount, CancellationToken ct);

        /// <summary>
        /// 终态确认（Success / Permanent / 丢弃已 Persist 后调用；Retryable 前不调）。
        /// 移除 Processing（或登记 Completed），使迟到 Enqueue 可被忽略。
        /// </summary>
        Task CompleteAsync(string batchToken, CancellationToken ct);

        /// <summary>
        /// 冷启动回收未 Complete 的认领（Processing → Pending）；返回回收条数。
        /// </summary>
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
