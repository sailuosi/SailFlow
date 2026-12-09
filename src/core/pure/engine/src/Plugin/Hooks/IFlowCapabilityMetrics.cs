namespace sailflow.hooks
{
    /// <summary>
    /// Gate / Hook / Outbox / Notifier 轻量计数（尽力而为，失败不影响主路径）。
    /// </summary>
    public interface IFlowCapabilityMetrics
    {
        /// <summary>Gate 拒绝次数 +1。</summary>
        void IncrementGateReject();
        /// <summary>同步 Hook 调用次数 +1。</summary>
        void IncrementSyncHook();
        /// <summary>Outbox 入队次数 +1。</summary>
        void IncrementOutboxEnqueue();
        /// <summary>Outbox 成功次数 +1。</summary>
        void IncrementOutboxSucceeded();
        /// <summary>Outbox 失败次数 +1。</summary>
        void IncrementOutboxFailed();
        /// <summary>Outbox 死信次数 +1。</summary>
        void IncrementOutboxDead();
        /// <summary>Notifier 派发次数 +1。</summary>
        void IncrementNotifierDispatch();
        /// <summary>同步 Hook 超时次数 +1。</summary>
        void IncrementSyncHookTimeout();
    }

    /// <summary>空实现：全部计数忽略。</summary>
    public sealed class NullFlowCapabilityMetrics : IFlowCapabilityMetrics
    {
        /// <summary>共享单例。</summary>
        public static readonly NullFlowCapabilityMetrics Instance = new();

        /// <inheritdoc />
        public void IncrementGateReject() { }
        /// <inheritdoc />
        public void IncrementSyncHook() { }
        /// <inheritdoc />
        public void IncrementOutboxEnqueue() { }
        /// <inheritdoc />
        public void IncrementOutboxSucceeded() { }
        /// <inheritdoc />
        public void IncrementOutboxFailed() { }
        /// <inheritdoc />
        public void IncrementOutboxDead() { }
        /// <inheritdoc />
        public void IncrementNotifierDispatch() { }
        /// <inheritdoc />
        public void IncrementSyncHookTimeout() { }
    }

    /// <summary>进程内计数，供测试或简易观测。</summary>
    public sealed class InMemoryFlowCapabilityMetrics : IFlowCapabilityMetrics
    {
        private long _gateReject;
        private long _syncHook;
        private long _outboxEnqueue;
        private long _outboxSucceeded;
        private long _outboxFailed;
        private long _outboxDead;
        private long _notifierDispatch;
        private long _syncHookTimeout;

        /// <summary>
        /// 获取或设置 GateReject。
        /// </summary>
        public long GateReject => _gateReject;
        /// <summary>
        /// 获取或设置 SyncHook。
        /// </summary>
        public long SyncHook => _syncHook;
        /// <summary>
        /// 获取或设置 OutboxEnqueue。
        /// </summary>
        public long OutboxEnqueue => _outboxEnqueue;
        /// <summary>
        /// 获取或设置 OutboxSucceeded。
        /// </summary>
        public long OutboxSucceeded => _outboxSucceeded;
        /// <summary>
        /// 获取或设置 OutboxFailed。
        /// </summary>
        public long OutboxFailed => _outboxFailed;
        /// <summary>
        /// 获取或设置 OutboxDead。
        /// </summary>
        public long OutboxDead => _outboxDead;
        /// <summary>
        /// 获取或设置 NotifierDispatch。
        /// </summary>
        public long NotifierDispatch => _notifierDispatch;
        /// <summary>
        /// 获取或设置 SyncHookTimeout。
        /// </summary>
        public long SyncHookTimeout => _syncHookTimeout;

        /// <summary>
        /// IncrementGateReject。
        /// </summary>
        public void IncrementGateReject() => System.Threading.Interlocked.Increment(ref _gateReject);
        /// <summary>
        /// IncrementSyncHook。
        /// </summary>
        public void IncrementSyncHook() => System.Threading.Interlocked.Increment(ref _syncHook);
        /// <summary>
        /// IncrementOutboxEnqueue。
        /// </summary>
        public void IncrementOutboxEnqueue() => System.Threading.Interlocked.Increment(ref _outboxEnqueue);
        /// <summary>
        /// IncrementOutboxSucceeded。
        /// </summary>
        public void IncrementOutboxSucceeded() => System.Threading.Interlocked.Increment(ref _outboxSucceeded);
        /// <summary>
        /// IncrementOutboxFailed。
        /// </summary>
        public void IncrementOutboxFailed() => System.Threading.Interlocked.Increment(ref _outboxFailed);
        /// <summary>
        /// IncrementOutboxDead。
        /// </summary>
        public void IncrementOutboxDead() => System.Threading.Interlocked.Increment(ref _outboxDead);
        /// <summary>
        /// IncrementNotifierDispatch。
        /// </summary>
        public void IncrementNotifierDispatch() => System.Threading.Interlocked.Increment(ref _notifierDispatch);
        /// <summary>
        /// IncrementSyncHookTimeout。
        /// </summary>
        public void IncrementSyncHookTimeout() => System.Threading.Interlocked.Increment(ref _syncHookTimeout);
    }
}
