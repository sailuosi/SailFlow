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
        private int _disposed;

        /// <summary>测试/宿主可注入日志；默认 Trace。</summary>
        public NotifyBatchPool(
            Action<string, string, object[]> warn = null,
            Action<string, string, object[]> debug = null)
        {
            _warn = warn ?? ((cat, fmt, args) => Trace.TraceWarning("[sailflow][" + cat + "] " + Format(fmt, args)));
            _debug = debug ?? ((cat, fmt, args) => Trace.TraceInformation("[sailflow][" + cat + "] " + Format(fmt, args)));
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

                _lanes[registration.Name] = new NotifyBatchLane(registration, _warn, _debug);
            }
        }

        /// <summary>提交后入队；非阻塞。未知通道记 Debug 并丢弃。</summary>
        public void Enqueue(string notifierName, TaskNotifyContext context)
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

            lane.Enqueue(context);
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

    /// <summary>池内节点（EnqueuedAt 不进对外 TaskNotifyContext）。</summary>
    internal sealed class NotifyBatchPoolItem
    {
        public TaskNotifyContext Context { get; init; }
        public DateTimeOffset EnqueuedAt { get; init; }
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

        public void Enqueue(TaskNotifyContext context)
        {
            var item = new NotifyBatchPoolItem
            {
                Context = context,
                EnqueuedAt = DateTimeOffset.UtcNow,
            };

            List<NotifyBatchPoolItem> discarded = null;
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
                    discarded = new List<NotifyBatchPoolItem> { item };
                }
                else
                {
                    _queue.Add(item);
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

            if (discarded != null)
            {
                foreach (var d in discarded)
                    LogDrop(d.Context, "池压≥3×Capacity，无法落入飞行窗");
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
                if (!CanStartBatchUnlocked(r.Items, out _))
                    _retries.Add(r);
                else
                    StartBatchUnlocked(r.Items, r.Attempt);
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
                if (batch == null || batch.Count == 0)
                    return;

                StartBatchUnlocked(batch, attempt: 0);
            }
        }

        int EffectiveMaxInFlightUnlocked()
        {
            var max = _options.MaxInFlight;
            if (_queue.Count >= _options.PoolCapacity)
                max = Math.Max(max, max * 2);
            return Math.Max(1, max);
        }

        /// <summary>按入池序取一批；跳过与飞行中 PI 冲突的条目（留在队列保序）。</summary>
        List<TaskNotifyContext> TakeBatchUnlocked()
        {
            var flushSize = Math.Max(1, _options.FlushSize);
            var taken = new List<TaskNotifyContext>(Math.Min(flushSize, _queue.Count));
            var removeIdx = new List<int>();

            for (var i = 0; i < _queue.Count && taken.Count < flushSize; i++)
            {
                var ctx = _queue[i].Context;
                var pi = ctx.ProcessInstanceId ?? string.Empty;
                if (_inFlightPis.Contains(pi))
                    continue;
                // 同批内可含同 PI；飞行中 PI 已在上方跳过
                taken.Add(ctx);
                removeIdx.Add(i);
            }

            if (taken.Count == 0)
                return null;

            for (var i = removeIdx.Count - 1; i >= 0; i--)
                _queue.RemoveAt(removeIdx[i]);

            return taken;
        }

        bool CanStartBatchUnlocked(List<TaskNotifyContext> items, out HashSet<string> pis)
        {
            pis = new HashSet<string>(StringComparer.Ordinal);
            foreach (var ctx in items)
            {
                var pi = ctx.ProcessInstanceId ?? string.Empty;
                if (_inFlightPis.Contains(pi))
                    return false;
                pis.Add(pi);
            }

            return _inFlight < EffectiveMaxInFlightUnlocked();
        }

        void StartBatchUnlocked(List<TaskNotifyContext> items, int attempt)
        {
            var pis = new HashSet<string>(StringComparer.Ordinal);
            foreach (var ctx in items)
                pis.Add(ctx.ProcessInstanceId ?? string.Empty);

            foreach (var pi in pis)
                _inFlightPis.Add(pi);
            _inFlight++;

            var handler = _registration.Handler;
            var name = _registration.Name;
            var title = _registration.Title;
            _ = Task.Run(() => DispatchAsync(handler, name, title, items, pis, attempt));
        }

        async Task DispatchAsync(
            ITaskNotifys handler,
            string name,
            string title,
            List<TaskNotifyContext> items,
            HashSet<string> pis,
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

            try
            {
                if (result.Outcome == NotifyOutcomeKind.Success)
                    return;

                if (result.Outcome == NotifyOutcomeKind.RetryableFailure && attempt < 3)
                {
                    var delaySec = 1 << attempt; // 1,2,4
                    lock (_gate)
                    {
                        _retries.Add(new RetryBatch
                        {
                            Items = items,
                            Attempt = attempt + 1,
                            DueUtc = DateTimeOffset.UtcNow.AddSeconds(delaySec),
                        });
                    }

                    _debug(
                        SailLogCategories.Notifier,
                        "批通知再投 名称={0} 次数={1} 条数={2} 消息={3}",
                        new object[] { name, attempt + 1, items.Count, result.Message ?? "-" });
                    return;
                }

                LogPermanent(name, title, items, result, uncaught);
            }
            finally
            {
                lock (_gate)
                {
                    _inFlight = Math.Max(0, _inFlight - 1);
                    foreach (var pi in pis)
                        _inFlightPis.Remove(pi);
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
            public int Attempt { get; init; }
            public DateTimeOffset DueUtc { get; init; }
        }
    }
}
