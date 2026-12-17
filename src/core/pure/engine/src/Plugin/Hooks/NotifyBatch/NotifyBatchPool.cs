using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using sailflow.log;

namespace sailflow.hooks
{
    /// <summary>
    /// Client 进程内批档通知池：FlushSize | Idle 凑批；同 PI 保序；MaxInFlight；C24 Outcome；C32 池压。
    /// 无对外 FlushNow。默认可丢窗（C5/C6）。
    /// </summary>
    public sealed class NotifyBatchPool : IDisposable
    {
        private readonly Dictionary<string, NotifyBatchLane> _lanes =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly object _lanesGate = new();
        private readonly Action<string, string, object[]> _warn;
        private readonly Action<string, string, object[]> _debug;
        private INotifyBatchStore _store;
        private int _disposed;

        /// <summary>测试/宿主可注入日志；默认 Trace。</summary>
        public NotifyBatchPool(
            Action<string, string, object[]> warn = null,
            Action<string, string, object[]> debug = null)
        {
            _warn = warn ?? ((cat, fmt, args) => Trace.TraceWarning("[sailflow][" + cat + "] " + Format(fmt, args)));
            _debug = debug ?? ((cat, fmt, args) => Trace.TraceInformation("[sailflow][" + cat + "] " + Format(fmt, args)));
        }

        /// <summary>可选硬化 Store；null 则纯内存。</summary>
        public INotifyBatchStore Store => _store;

        /// <summary>挂载硬化 Store（C29）；不调 NotifyAsync。</summary>
        public void UseStore(INotifyBatchStore store)
        {
            ArgumentNullException.ThrowIfNull(store);
            Volatile.Write(ref _store, store);
            lock (_lanesGate)
            {
                foreach (var lane in _lanes.Values)
                    lane.BindStoreCallbacks(PersistBestEffort, CompleteBestEffort);
            }
        }

        /// <summary>确保某批档通道的车道（注册时调用）。</summary>
        public void EnsureLane(BatchNotifierRegistration registration)
        {
            ArgumentNullException.ThrowIfNull(registration);
            if (Volatile.Read(ref _disposed) == 1)
                throw new ObjectDisposedException(nameof(NotifyBatchPool));

            lock (_lanesGate)
            {
                if (_lanes.TryGetValue(registration.Name, out var existing))
                {
                    existing.UpdateRegistration(registration);
                    return;
                }

                var lane = new NotifyBatchLane(registration, _warn, _debug);
                lane.BindStoreCallbacks(PersistBestEffort, CompleteBestEffort);
                _lanes[registration.Name] = lane;
            }
        }

        /// <summary>提交后入队；非阻塞。未知通道记 Debug 并丢弃。</summary>
        public void Enqueue(string notifierName, TaskNotifyContext context)
        {
            EnqueueCore(notifierName, context, token: null, persist: true);
        }

        /// <summary>冷启动从 Store 灌入内存（已持久化，不再写 Store）。</summary>
        public void EnqueueRecovered(NotifyBatchStoreItem item)
        {
            if (item?.Context == null || string.IsNullOrWhiteSpace(item.NotifierName))
                return;
            EnqueueCore(item.NotifierName, item.Context, item.Token, persist: false);
        }

        /// <summary>Recover + Dequeue 灌池（宿主冷启动可调）。</summary>
        public async Task RecoverFromStoreAsync(CancellationToken ct = default)
        {
            var store = Volatile.Read(ref _store);
            if (store == null)
                return;

            try
            {
                await store.RecoverAsync(ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _warn(
                    SailLogCategories.Notifier,
                    "批池 Store.Recover 失败: {0}",
                    new object[] { ex.Message });
            }

            while (!ct.IsCancellationRequested)
            {
                List<NotifyBatchStoreItem> batch;
                try
                {
                    batch = await store.DequeueAsync(100, ct).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _warn(
                        SailLogCategories.Notifier,
                        "批池 Store.Dequeue 失败: {0}",
                        new object[] { ex.Message });
                    break;
                }

                if (batch == null || batch.Count == 0)
                    break;

                foreach (var item in batch)
                    EnqueueRecovered(item);
            }
        }

        void EnqueueCore(string notifierName, TaskNotifyContext context, string token, bool persist)
        {
            if (Volatile.Read(ref _disposed) == 1)
                return;
            if (context == null || string.IsNullOrWhiteSpace(notifierName))
                return;

            NotifyBatchLane lane;
            lock (_lanesGate)
            {
                if (!_lanes.TryGetValue(notifierName, out lane))
                {
                    _debug(
                        SailLogCategories.Notifier,
                        "批池无车道 名称={0} 待办={1}",
                        new object[] { notifierName, context.TaskId ?? "-" });
                    return;
                }
            }

            token ??= Guid.NewGuid().ToString("N");
            lane.Enqueue(context, token, persist);
        }

        void PersistBestEffort(string notifierName, NotifyBatchPoolItem item)
        {
            var store = Volatile.Read(ref _store);
            if (store == null || item == null)
                return;

            var row = new NotifyBatchStoreItem
            {
                Token = item.Token,
                Context = item.Context,
                EnqueuedAt = item.EnqueuedAt,
                NotifierName = notifierName,
            };

            // 火忘：不堵 CommitOnSuccess；宿主须忽略已 Complete 的迟到 Enqueue
            _ = Task.Run(async () =>
            {
                try
                {
                    await store.EnqueueAsync(new List<NotifyBatchStoreItem> { row }, CancellationToken.None)
                        .ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _warn(
                        SailLogCategories.Notifier,
                        "批池 Store.Enqueue 失败 名称={0} Token={1}: {2}",
                        new object[] { notifierName, item.Token, ex.Message });
                }
            });
        }

        void CompleteBestEffort(IEnumerable<string> tokens)
        {
            var store = Volatile.Read(ref _store);
            if (store == null || tokens == null)
                return;

            foreach (var token in tokens)
            {
                if (string.IsNullOrWhiteSpace(token))
                    continue;
                var t = token;
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await store.CompleteAsync(t, CancellationToken.None).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        _warn(
                            SailLogCategories.Notifier,
                            "批池 Store.Complete 失败 Token={0}: {1}",
                            new object[] { t, ex.Message });
                    }
                });
            }
        }

        /// <summary>飞行/组批键：有 PI 用 pi:；空 PI 用 tok:Token，避免互串。</summary>
        internal static string FlightKey(TaskNotifyContext ctx, string token)
        {
            var pi = ctx?.ProcessInstanceId;
            if (!string.IsNullOrEmpty(pi))
                return "pi:" + pi;
            return "tok:" + (token ?? string.Empty);
        }

        /// <summary>各车道待分发条数之和（测试）。</summary>
        public int PendingCount
        {
            get
            {
                lock (_lanesGate)
                    return _lanes.Values.Sum(l => l.PendingCount);
            }
        }

        /// <summary>累计因 C32 丢弃的条数（测试）。</summary>
        public long DroppedCount
        {
            get
            {
                lock (_lanesGate)
                    return _lanes.Values.Sum(l => l.DroppedCount);
            }
        }

        /// <summary>各车道飞行批之和（含 Retryable 退避占座；测试）。</summary>
        public int InFlightCount
        {
            get
            {
                lock (_lanesGate)
                    return _lanes.Values.Sum(l => l.InFlightCount);
            }
        }

        /// <summary>各车道待重投批之和（测试）。</summary>
        public int RetryCount
        {
            get
            {
                lock (_lanesGate)
                    return _lanes.Values.Sum(l => l.RetryCount);
            }
        }

        /// <summary>等待队列与飞行批清空（测试辅助）。</summary>
        public async Task WaitDrainAsync(TimeSpan timeout, CancellationToken ct = default)
        {
            var sw = Stopwatch.StartNew();
            while (sw.Elapsed < timeout)
            {
                ct.ThrowIfCancellationRequested();
                bool busy;
                lock (_lanesGate)
                    busy = _lanes.Values.Any(l =>
                        l.PendingCount > 0 || l.InFlightCount > 0 || l.RetryCount > 0);
                if (!busy)
                    return;
                await Task.Delay(20, ct).ConfigureAwait(false);
            }

            throw new TimeoutException("NotifyBatchPool drain timeout.");
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 1)
                return;

            List<NotifyBatchLane> lanes;
            lock (_lanesGate)
            {
                lanes = _lanes.Values.ToList();
                _lanes.Clear();
            }

            foreach (var lane in lanes)
            {
                try
                {
                    lane.Dispose();
                }
                catch (Exception ex)
                {
                    Trace.TraceWarning($"[sailflow] NotifyBatchLane dispose failed: {ex.Message}");
                }
            }
        }

        static string Format(string fmt, object[] args)
        {
            try
            {
                return args == null || args.Length == 0 ? fmt : string.Format(fmt, args);
            }
            catch
            {
                return fmt;
            }
        }
    }

    /// <summary>池内节点（EnqueuedAt / Token 不进对外 TaskNotifyContext）。</summary>
    internal sealed class NotifyBatchPoolItem
    {
        public TaskNotifyContext Context { get; init; }
        public DateTimeOffset EnqueuedAt { get; init; }
        public string Token { get; init; }
    }

    internal sealed class NotifyBatchLane : IDisposable
    {
        private readonly object _gate = new();
        private readonly List<NotifyBatchPoolItem> _queue = new();
        private readonly List<RetryBatch> _retries = new();
        private readonly HashSet<string> _inFlightPis = new(StringComparer.Ordinal);
        private readonly Action<string, string, object[]> _warn;
        private readonly Action<string, string, object[]> _debug;
        private readonly CancellationTokenSource _cts = new();
        private readonly Task _loop;

        private BatchNotifierRegistration _registration;
        private NotifyBatchOptions _options;
        private Action<string, NotifyBatchPoolItem> _persist;
        private Action<IEnumerable<string>> _complete;
        private int _inFlight;
        private long _dropped;
        private DateTimeOffset _lastEnqueueUtc = DateTimeOffset.UtcNow;
        private int _disposed;

        public NotifyBatchLane(
            BatchNotifierRegistration registration,
            Action<string, string, object[]> warn,
            Action<string, string, object[]> debug)
        {
            _registration = registration ?? throw new ArgumentNullException(nameof(registration));
            _options = (registration.Options ?? new NotifyBatchOptions()).Normalized();
            _warn = warn;
            _debug = debug;
            _loop = Task.Run(() => LoopAsync(_cts.Token));
        }

        public void BindStoreCallbacks(
            Action<string, NotifyBatchPoolItem> persist,
            Action<IEnumerable<string>> complete)
        {
            _persist = persist;
            _complete = complete;
        }

        public int PendingCount
        {
            get { lock (_gate) return _queue.Count; }
        }

        public int InFlightCount
        {
            get { lock (_gate) return _inFlight; }
        }

        public long DroppedCount => Interlocked.Read(ref _dropped);

        public int RetryCount
        {
            get { lock (_gate) return _retries.Count; }
        }

        public void UpdateRegistration(BatchNotifierRegistration registration)
        {
            lock (_gate)
            {
                _registration = registration;
                _options = (registration.Options ?? new NotifyBatchOptions()).Normalized();
            }
        }

        public void Enqueue(TaskNotifyContext context, string token, bool persist)
        {
            var item = new NotifyBatchPoolItem
            {
                Context = context,
                EnqueuedAt = DateTimeOffset.UtcNow,
                Token = token ?? Guid.NewGuid().ToString("N"),
            };

            List<NotifyBatchPoolItem> discarded = null;
            var enqueued = false;
            lock (_gate)
            {
                if (Volatile.Read(ref _disposed) == 1)
                    return;

                _lastEnqueueUtc = item.EnqueuedAt;
                var capacity = _options.PoolCapacity;
                var hard = capacity * 3;

                if (_queue.Count >= hard)
                    TryStartDispatchUnlocked(force: true);

                if (_queue.Count >= hard)
                {
                    // 本条未入队：不 Persist，仅丢弃日志
                    discarded = new List<NotifyBatchPoolItem> { item };
                }
                else
                {
                    _queue.Add(item);
                    enqueued = true;
                    if (_queue.Count >= hard)
                        TryStartDispatchUnlocked(force: true);

                    while (_queue.Count > hard)
                    {
                        discarded ??= new List<NotifyBatchPoolItem>();
                        discarded.Add(_queue[0]);
                        _queue.RemoveAt(0);
                    }

                    if (_queue.Count >= _options.FlushSize || _queue.Count >= capacity)
                        TryStartDispatchUnlocked(force: _queue.Count >= capacity);
                }
            }

            // 仅确认入队后再 Persist（火忘）
            if (enqueued && persist)
                _persist?.Invoke(_registration.Name, item);

            if (discarded != null)
            {
                foreach (var d in discarded)
                {
                    LogDrop(d.Context, "池压≥3×Capacity，无法落入飞行窗");
                    // 本条因 hard 未入队：未 Persist，不 Complete；队头挤出：已入队可能已 Persist → Complete
                    if (ReferenceEquals(d, item) && !enqueued)
                        continue;
                    _complete?.Invoke(new[] { d.Token });
                }
            }
        }

        async Task LoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    TimeSpan delay;
                    lock (_gate)
                    {
                        var pressure = _queue.Count >= _options.PoolCapacity;
                        var baseInterval = _options.PeriodicInterval
                            ?? TimeSpan.FromMilliseconds(Math.Max(50, _options.FlushInterval.TotalMilliseconds / 4));
                        delay = pressure
                            ? TimeSpan.FromMilliseconds(Math.Max(20, baseInterval.TotalMilliseconds / 4))
                            : baseInterval;

                        PumpRetriesUnlocked();
                        var idleDue = _queue.Count > 0
                            && (DateTimeOffset.UtcNow - _lastEnqueueUtc) >= _options.FlushInterval;
                        if (_queue.Count >= _options.FlushSize || idleDue || pressure)
                            TryStartDispatchUnlocked(force: pressure);
                    }

                    await Task.Delay(delay, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _warn(
                        SailLogCategories.Notifier,
                        "批池调度异常 名称={0}: {1}",
                        new object[] { _registration.Name, ex.Message });
                    try
                    {
                        await Task.Delay(200, ct).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }
        }

        void PumpRetriesUnlocked()
        {
            if (_retries.Count == 0)
                return;

            var now = DateTimeOffset.UtcNow;
            for (var i = _retries.Count - 1; i >= 0; i--)
            {
                var r = _retries[i];
                if (r.DueUtc > now)
                    continue;
                _retries.RemoveAt(i);
                // 重试期间仍占飞行键与 _inFlight 席位，直接再投，勿 StartBatchUnlocked 重复占座
                var handler = _registration.Handler;
                var name = _registration.Name;
                var title = _registration.Title;
                _ = Task.Run(() => DispatchAsync(
                    handler, name, title, r.Items, r.Tokens, r.FlightKeys, r.Attempt));
            }
        }

        void TryStartDispatchUnlocked(bool force)
        {
            while (true)
            {
                var maxFlight = EffectiveMaxInFlightUnlocked();
                if (_inFlight >= maxFlight)
                    return;
                if (_queue.Count == 0)
                    return;
                if (!force
                    && _queue.Count < _options.FlushSize
                    && (DateTimeOffset.UtcNow - _lastEnqueueUtc) < _options.FlushInterval
                    && _queue.Count < _options.PoolCapacity)
                    return;

                var batch = TakeBatchUnlocked();
                if (batch.items == null || batch.items.Count == 0)
                    return;

                StartBatchUnlocked(batch.items, batch.tokens, attempt: 0);
            }
        }

        int EffectiveMaxInFlightUnlocked()
        {
            var max = _options.MaxInFlight;
            if (_queue.Count >= _options.PoolCapacity)
                max = Math.Max(max, max * 2);
            return Math.Max(1, max);
        }

        /// <summary>按入池序取一批；跳过与飞行中 FlightKey 冲突的条目（留在队列保序）。</summary>
        (List<TaskNotifyContext> items, List<string> tokens) TakeBatchUnlocked()
        {
            var flushSize = Math.Max(1, _options.FlushSize);
            var taken = new List<TaskNotifyContext>(Math.Min(flushSize, _queue.Count));
            var tokens = new List<string>(Math.Min(flushSize, _queue.Count));
            var removeIdx = new List<int>();

            for (var i = 0; i < _queue.Count && taken.Count < flushSize; i++)
            {
                var row = _queue[i];
                var key = NotifyBatchPool.FlightKey(row.Context, row.Token);
                if (_inFlightPis.Contains(key))
                    continue;
                taken.Add(row.Context);
                tokens.Add(row.Token);
                removeIdx.Add(i);
            }

            if (taken.Count == 0)
                return (null, null);

            for (var i = removeIdx.Count - 1; i >= 0; i--)
                _queue.RemoveAt(removeIdx[i]);

            return (taken, tokens);
        }

        bool CanStartBatchUnlocked(
            List<TaskNotifyContext> items,
            List<string> tokens,
            out HashSet<string> keys)
        {
            keys = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < items.Count; i++)
            {
                var key = NotifyBatchPool.FlightKey(items[i], tokens[i]);
                if (_inFlightPis.Contains(key))
                    return false;
                keys.Add(key);
            }

            return _inFlight < EffectiveMaxInFlightUnlocked();
        }

        void StartBatchUnlocked(List<TaskNotifyContext> items, List<string> tokens, int attempt)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < items.Count; i++)
                keys.Add(NotifyBatchPool.FlightKey(items[i], tokens[i]));

            foreach (var key in keys)
                _inFlightPis.Add(key);
            _inFlight++;

            var handler = _registration.Handler;
            var name = _registration.Name;
            var title = _registration.Title;
            _ = Task.Run(() => DispatchAsync(handler, name, title, items, tokens, keys, attempt));
        }

        async Task DispatchAsync(
            ITaskNotifys handler,
            string name,
            string title,
            List<TaskNotifyContext> items,
            List<string> tokens,
            HashSet<string> flightKeys,
            int attempt)
        {
            NotifyResult result = null;
            Exception uncaught = null;
            try
            {
                result = await handler.NotifyAsync(items, _cts.Token).ConfigureAwait(false)
                    ?? NotifyResult.Permanent("NotifyAsync returned null");
            }
            catch (Exception ex)
            {
                uncaught = ex;
                result = NotifyResult.Permanent(ex.Message);
            }

            var releaseFlight = true;
            try
            {
                if (result.Outcome == NotifyOutcomeKind.Success)
                {
                    _complete?.Invoke(tokens);
                    return;
                }

                // Retryable：再投最多 3 次（总调用 ≤4）；退避窗内保留飞行键，防同 PI 乱序起飞
                if (result.Outcome == NotifyOutcomeKind.RetryableFailure && attempt < 3)
                {
                    var delaySec = 1 << attempt; // 1,2,4
                    lock (_gate)
                    {
                        _retries.Add(new RetryBatch
                        {
                            Items = items,
                            Tokens = tokens,
                            FlightKeys = flightKeys,
                            Attempt = attempt + 1,
                            DueUtc = DateTimeOffset.UtcNow.AddSeconds(delaySec),
                        });
                    }

                    _debug(
                        SailLogCategories.Notifier,
                        "批通知再投 名称={0} 次数={1} 条数={2} 消息={3}",
                        new object[] { name, attempt + 1, items.Count, result.Message ?? "-" });
                    releaseFlight = false;
                    return;
                }

                LogPermanent(name, title, items, result, uncaught);
                _complete?.Invoke(tokens);
            }
            finally
            {
                lock (_gate)
                {
                    if (releaseFlight)
                    {
                        _inFlight = Math.Max(0, _inFlight - 1);
                        foreach (var key in flightKeys)
                            _inFlightPis.Remove(key);
                    }

                    TryStartDispatchUnlocked(force: _queue.Count >= _options.PoolCapacity);
                }
            }
        }

        void LogPermanent(
            string name,
            string title,
            List<TaskNotifyContext> items,
            NotifyResult result,
            Exception uncaught)
        {
            var sample = string.Join(",", items.Take(5).Select(i => i.TaskId ?? "-"));
            var msg = result?.Message ?? uncaught?.Message ?? "-";
            _warn(
                SailLogCategories.Notifier,
                "批通知 Permanent 名称={0} Outcome={1} ItemCount={2} Message={3} TaskIds={4}",
                new object[]
                {
                    CapabilityPluginNames.Display(name, title),
                    result?.Outcome.ToString() ?? "PermanentFailure",
                    items.Count,
                    msg,
                    sample,
                });
        }

        void LogDrop(TaskNotifyContext ctx, string reason)
        {
            Interlocked.Increment(ref _dropped);
            _warn(
                SailLogCategories.Notifier,
                "批池丢弃 名称={0} Outcome=Dropped ItemCount=1 Message={1} TaskId={2} PI={3}",
                new object[]
                {
                    CapabilityPluginNames.Display(_registration.Name, _registration.Title),
                    reason,
                    ctx?.TaskId ?? "-",
                    ctx?.ProcessInstanceId ?? "-",
                });
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 1)
                return;
            try
            {
                _cts.Cancel();
            }
            catch
            {
                // ignore
            }

            try
            {
                _loop.Wait(TimeSpan.FromSeconds(2));
            }
            catch
            {
                // ignore
            }

            _cts.Dispose();
        }

        sealed class RetryBatch
        {
            public List<TaskNotifyContext> Items { get; init; }
            public List<string> Tokens { get; init; }
            public HashSet<string> FlightKeys { get; init; }
            public int Attempt { get; init; }
            public DateTimeOffset DueUtc { get; init; }
        }
    }
}
