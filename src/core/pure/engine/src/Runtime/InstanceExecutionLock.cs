using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace sailflow.run{
    /// <summary>
    /// 本机按业务键（通常 BizPK）串行办理动词（Start/Run/Withdraw/SendBack/…）。
    /// 字典私有；外部仅可 <see cref="CleanupIdle"/> 按空闲 TTL 销户。
    /// 同线程同键可重入（嵌套 <see cref="Acquire"/> 不再 Wait）。
    /// </summary>
    public static class InstanceExecutionLock
    {
        sealed class Entry
        {
            public readonly SemaphoreSlim Sem = new(1, 1);
            public long LastReleaseTicks = Environment.TickCount64;
        }

        static readonly ConcurrentDictionary<string, Entry> Locks =
            new(StringComparer.Ordinal);

        static readonly AsyncLocal<Dictionary<string, int>> HeldDepth =
            new();

        /// <summary>当前锁表条目数（监控用）。</summary>
        public static int Count => Locks.Count;

        /// <summary>等待实例锁的上限，超时抛 <see cref="TimeoutException"/>，避免请求无限挂起。</summary>
        public static readonly TimeSpan DefaultWaitTimeout = TimeSpan.FromSeconds(20);

        /// <summary>获取并进入锁；Dispose 时 Release 并刷新空闲时间戳。</summary>
        public static IDisposable Acquire(string key)
            => Acquire(key, DefaultWaitTimeout);

        /// <summary>获取并进入锁；等待超过 <paramref name="timeout"/> 则失败。</summary>
        public static IDisposable Acquire(string key, TimeSpan timeout)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("Instance lock key is required.", nameof(key));

            if (TryEnterReentrant(key, out var lease))
                return lease;

            while (true)
            {
                var entry = Locks.GetOrAdd(key, _ => new Entry());
                try
                {
                    if (!entry.Sem.Wait(timeout))
                        throw new TimeoutException("Timed out waiting for instance lock: " + key);
                }
                catch (ObjectDisposedException)
                {
                    // Cleaner 已 Dispose 本 Entry；换新再抢
                    continue;
                }

                if (!Locks.TryGetValue(key, out var current) || !ReferenceEquals(current, entry))
                {
                    // Wait 后字典项已换：释放误抢的旧 Sem，重试
                    try { entry.Sem.Release(); }
                    catch (ObjectDisposedException) { /* ignore */ }
                    continue;
                }

                RecordHeld(key);
                return new Lease(entry, key, reentrant: false);
            }
        }

        /// <summary>
        /// 异步获取锁（可取消）。取消时不持有锁；Dispose 语义同 <see cref="Acquire"/>。
        /// </summary>
        public static Task<IDisposable> AcquireAsync(string key, CancellationToken cancellationToken = default)
            => AcquireAsync(key, DefaultWaitTimeout, cancellationToken);

        /// <summary>
        /// 异步获取锁（可取消）。取消或超时时不持有锁；Dispose 语义同 <see cref="Acquire(string)"/>。
        /// </summary>
        public static async Task<IDisposable> AcquireAsync(
            string key,
            TimeSpan timeout,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("Instance lock key is required.", nameof(key));

            cancellationToken.ThrowIfCancellationRequested();

            if (TryEnterReentrant(key, out var lease))
                return lease;

            while (true)
            {
                var entry = Locks.GetOrAdd(key, _ => new Entry());
                try
                {
                    if (!await entry.Sem.WaitAsync(timeout, cancellationToken).ConfigureAwait(false))
                        throw new TimeoutException("Timed out waiting for instance lock: " + key);
                }
                catch (ObjectDisposedException)
                {
                    continue;
                }

                if (!Locks.TryGetValue(key, out var current) || !ReferenceEquals(current, entry))
                {
                    try { entry.Sem.Release(); }
                    catch (ObjectDisposedException) { /* ignore */ }
                    continue;
                }

                RecordHeld(key);
                return new Lease(entry, key, reentrant: false);
            }
        }

        /// <summary>同线程是否已持有该键（含重入层）。</summary>
        public static bool IsHeldByCurrentThread(string key)
        {
            if (string.IsNullOrEmpty(key))
                return false;
            var held = HeldDepth.Value;
            return held != null && held.TryGetValue(key, out var depth) && depth > 0;
        }

        static bool TryEnterReentrant(string key, out IDisposable lease)
        {
            var held = HeldDepth.Value;
            if (held != null && held.TryGetValue(key, out var depth) && depth > 0)
            {
                held[key] = depth + 1;
                lease = new ReentrantLease(key);
                return true;
            }

            lease = null;
            return false;
        }

        static void RecordHeld(string key)
        {
            var held = HeldDepth.Value;
            if (held == null)
            {
                held = new Dictionary<string, int>(StringComparer.Ordinal);
                HeldDepth.Value = held;
            }

            held.TryGetValue(key, out var depth);
            held[key] = depth + 1;
        }

        static void ReleaseHeld(string key, Entry entry, bool acquiredSemaphore)
        {
            var held = HeldDepth.Value;
            if (held != null && held.TryGetValue(key, out var depth))
            {
                if (depth <= 1)
                    held.Remove(key);
                else
                    held[key] = depth - 1;
            }

            // 即使 AsyncLocal 丢失，持有信号量的 Lease 仍必须 Release，否则同实例办理/终止会一直等到超时。
            if (!acquiredSemaphore)
                return;

            if (entry == null)
                return;

            Volatile.Write(ref entry.LastReleaseTicks, Environment.TickCount64);
            try
            {
                entry.Sem.Release();
            }
            catch (ObjectDisposedException)
            {
                // 极端：清理与 Release 交错；锁已销户，忽略
            }
            catch (SemaphoreFullException)
            {
                // 重复释放：忽略
            }
        }

        /// <summary>
        /// 清理空闲超过 <paramref name="idleTtl"/> 且无人占用（CurrentCount==1）的条目。
        /// 返回实际 Dispose 的数量。
        /// </summary>
        public static int CleanupIdle(TimeSpan idleTtl)
        {
            if (idleTtl <= TimeSpan.Zero)
                return 0;

            var now = Environment.TickCount64;
            var ttlMs = (long)idleTtl.TotalMilliseconds;
            if (ttlMs <= 0)
                return 0;

            var removed = 0;
            foreach (var kv in Locks)
            {
                var entry = kv.Value;
                if (entry.Sem.CurrentCount != 1)
                    continue;

                var last = Volatile.Read(ref entry.LastReleaseTicks);
                var idle = now - last;
                if (idle < ttlMs)
                    continue;

                if (!Locks.TryRemove(kv.Key, out var taken) || !ReferenceEquals(taken, entry))
                {
                    if (taken != null)
                        Locks.TryAdd(kv.Key, taken);
                    continue;
                }

                // Remove 后再确认一次空闲，避免与 Acquire 竞态
                if (taken.Sem.CurrentCount != 1)
                {
                    Locks.TryAdd(kv.Key, taken);
                    continue;
                }

                // Wait(0) 独占后再 Dispose，避免 Acquire 已 GetOrAdd 到本 Entry 后被 Dispose
                var owned = false;
                try
                {
                    owned = taken.Sem.Wait(0);
                }
                catch (ObjectDisposedException)
                {
                    continue;
                }

                if (!owned)
                {
                    Locks.TryAdd(kv.Key, taken);
                    continue;
                }

                try
                {
                    taken.Sem.Dispose();
                    removed++;
                }
                catch
                {
                    /* ignore dispose races */
                }
            }

            return removed;
        }

        sealed class ReentrantLease : IDisposable
        {
            readonly string _key;
            int _disposed;

            public ReentrantLease(string key) => _key = key;

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _disposed, 1) != 0)
                    return;
                ReleaseHeld(_key, entry: null, acquiredSemaphore: false);
            }
        }

        sealed class Lease : IDisposable
        {
            Entry _entry;
            readonly string _key;
            readonly bool _reentrant;
            int _disposed;

            public Lease(Entry entry, string key, bool reentrant)
            {
                _entry = entry;
                _key = key;
                _reentrant = reentrant;
            }

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _disposed, 1) != 0)
                    return;

                var entry = _entry;
                _entry = null;
                ReleaseHeld(_key, entry, acquiredSemaphore: !_reentrant);
            }
        }
    }
}
