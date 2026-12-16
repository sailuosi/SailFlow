using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;

namespace sailflow.hooks
{
    /// <summary>Outbox 消费：认领与逐条短事务隔离（Phase 2）。</summary>
    public sealed class HookOutboxWorker
    {
        /// <summary>
        /// 初始化 HookOutboxWorker 的新实例。
        /// </summary>
        public HookOutboxWorker(SailClient client, HookOutboxOptions options = null)
        {
            Sail = client ?? throw new ArgumentNullException(nameof(client));
            Options = options ?? client.HookOutboxOptions ?? new HookOutboxOptions();
            Dispatcher = new FlowCapabilityDispatcher(client);
        }

        /// <summary>
        /// 获取或设置 Sail。
        /// </summary>
        public SailClient Sail { get; }
        /// <summary>
        /// 获取或设置 Options。
        /// </summary>
        public HookOutboxOptions Options { get; }
        /// <summary>
        /// 获取或设置 Dispatcher。
        /// </summary>
        public FlowCapabilityDispatcher Dispatcher { get; }

        /// <summary>认领一批 Pending，逐条 dispatch + 标记（各自短事务）。</summary>
        public int ProcessPending(int? limit = null, CancellationToken cancellationToken = default) =>
            ProcessPendingAsync(limit, cancellationToken).GetAwaiter().GetResult();

        /// <summary>
        /// ProcessPendingAsync。
        /// </summary>
        public async Task<int> ProcessPendingAsync(int? limit = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var batchSize = limit ?? Options.BatchSize;
            var om = Sail.ManagerFactory.HookOutbox;
            IList<HookOutboxEntity> claimed;

            using (var claimKit = Sail.UseRunSQL())
            {
                claimKit.beginTransaction();
                try
                {
                    var now = DateTime.UtcNow;
                    var staleBefore = now.AddSeconds(-Options.ProcessingStaleSeconds);
                    om.ReclaimStaleProcessing(claimKit, staleBefore, now);
                    claimed = om.TryClaimPending(
                        claimKit,
                        batchSize,
                        Options.MaxAttempts,
                        Options.LeaseSeconds);
                    claimKit.commit();
                }
                catch (Exception ex)
                {
                    Trace.TraceWarning($"[sailflow] Hook outbox claim failed: {ex.Message}");
                    throw;
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            var processed = await Dispatcher.DispatchClaimedOutboxAsync(
                claimed,
                Options.MaxAttempts,
                cancellationToken).ConfigureAwait(false);

            return processed;
        }

        /// <summary>按 Options TTL 清理终态 Outbox（可单独由 Host 定时唤起）。</summary>
        public int PurgeExpiredTerminal(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using (var kit = Sail.UseRunSQL())
            {
                kit.beginTransaction();
                try
                {
                    var n = Sail.ManagerFactory.HookOutbox.PurgeExpiredTerminal(
                        kit,
                        Options.SucceededRetentionDays,
                        Options.DeadRetentionDays,
                        Options.PurgeBatchSize);
                    kit.commit();
                    return n;
                }
                catch
                {
                    throw;
                }
            }
        }

        /// <summary>
        /// 认领始终使用独立短事务（忽略传入 kit，避免未提交事务上认领+投递自锁/回滚后重复投）。
        /// </summary>
        public int ProcessPending(SQLBuilder kit, int limit = 50) =>
            ProcessPending(kit, limit, Options.MaxAttempts);

        /// <summary>
        /// ProcessPending（kit 参数保留兼容；认领不使用该连接）。
        /// </summary>
        public int ProcessPending(SQLBuilder kit, int limit, int maxAttempts)
        {
            _ = kit; // 兼容旧签名；禁止在调用方未提交事务上 claim
            var om = Sail.ManagerFactory.HookOutbox;
            IList<HookOutboxEntity> claimed;
            using (var claimKit = Sail.UseRunSQL())
            {
                claimKit.beginTransaction();
                try
                {
                    var now = DateTime.UtcNow;
                    om.ReclaimStaleProcessing(
                        claimKit,
                        now.AddSeconds(-Options.ProcessingStaleSeconds),
                        now);
                    claimed = om.TryClaimPending(claimKit, limit, maxAttempts, Options.LeaseSeconds);
                    claimKit.commit();
                }
                catch
                {
                    throw;
                }
            }

            return Dispatcher.DispatchClaimedOutbox(claimed, maxAttempts);
        }
    }
}
