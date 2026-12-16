using System.Collections.Concurrent;
using sailflow.hooks;

namespace sailflow.engine.tests;

/// <summary>
/// 测试用硬化 Store：Pending / Processing / Completed 三态。
/// Dequeue=认领；Complete=终态；Recover 将 Processing 放回 Pending。
/// </summary>
internal sealed class InMemoryNotifyBatchStore : INotifyBatchStore
{
    private readonly object _gate = new();
    private readonly Dictionary<string, NotifyBatchStoreItem> _pending =
        new(StringComparer.Ordinal);
    private readonly Dictionary<string, NotifyBatchStoreItem> _processing =
        new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, byte> _completed =
        new(StringComparer.Ordinal);

    public int PendingCount
    {
        get { lock (_gate) return _pending.Count; }
    }

    public int ProcessingCount
    {
        get { lock (_gate) return _processing.Count; }
    }

    public int CompletedCount => _completed.Count;
    public int RecoverCalls { get; private set; }

    public Task EnqueueAsync(List<NotifyBatchStoreItem> items, CancellationToken ct)
    {
        lock (_gate)
        {
            foreach (var item in items)
            {
                if (_completed.ContainsKey(item.Token))
                    continue;
                if (_processing.ContainsKey(item.Token))
                    continue;
                _pending[item.Token] = item;
            }
        }

        return Task.CompletedTask;
    }

    public Task<List<NotifyBatchStoreItem>> DequeueAsync(int maxCount, CancellationToken ct)
    {
        var list = new List<NotifyBatchStoreItem>();
        lock (_gate)
        {
            foreach (var kv in _pending.ToList())
            {
                if (list.Count >= maxCount)
                    break;
                if (!_pending.Remove(kv.Key))
                    continue;
                _processing[kv.Key] = kv.Value;
                list.Add(kv.Value);
            }
        }

        return Task.FromResult(list);
    }

    public Task CompleteAsync(string batchToken, CancellationToken ct)
    {
        lock (_gate)
        {
            _pending.Remove(batchToken);
            _processing.Remove(batchToken);
        }

        _completed[batchToken] = 0;
        return Task.CompletedTask;
    }

    public Task<int> RecoverAsync(CancellationToken ct)
    {
        RecoverCalls++;
        var n = 0;
        lock (_gate)
        {
            foreach (var kv in _processing.ToList())
            {
                _processing.Remove(kv.Key);
                _pending[kv.Key] = kv.Value;
                n++;
            }
        }

        return Task.FromResult(n);
    }
}
