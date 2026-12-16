using System.Collections.Concurrent;
using sailflow.hooks;

namespace sailflow.engine.tests;

/// <summary>测试用硬化 Store（进程内字典）。</summary>
internal sealed class InMemoryNotifyBatchStore : INotifyBatchStore
{
    private readonly ConcurrentDictionary<string, NotifyBatchStoreItem> _pending =
        new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, byte> _completed =
        new(StringComparer.Ordinal);

    public int PendingCount => _pending.Count;
    public int CompletedCount => _completed.Count;
    public int RecoverCalls { get; private set; }

    public Task EnqueueAsync(List<NotifyBatchStoreItem> items, CancellationToken ct)
    {
        foreach (var item in items)
        {
            if (_completed.ContainsKey(item.Token))
                continue;
            _pending[item.Token] = item;
        }

        return Task.CompletedTask;
    }

    public Task<List<NotifyBatchStoreItem>> DequeueAsync(int maxCount, CancellationToken ct)
    {
        var list = new List<NotifyBatchStoreItem>();
        foreach (var kv in _pending)
        {
            if (list.Count >= maxCount)
                break;
            if (_pending.TryRemove(kv.Key, out var item))
                list.Add(item);
        }

        return Task.FromResult(list);
    }

    public Task CompleteAsync(string batchToken, CancellationToken ct)
    {
        _pending.TryRemove(batchToken, out _);
        _completed[batchToken] = 0;
        return Task.CompletedTask;
    }

    public Task<int> RecoverAsync(CancellationToken ct)
    {
        RecoverCalls++;
        return Task.FromResult(_pending.Count);
    }
}
