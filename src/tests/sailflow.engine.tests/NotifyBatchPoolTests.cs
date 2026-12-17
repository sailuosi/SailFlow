using System.Collections.Concurrent;
using sailflow.hooks;
using Xunit;

namespace sailflow.engine.tests;

public sealed class NotifyBatchPoolTests
{
    [Fact]
    public async Task FlushSize_triggers_batch_notify()
    {
        var calls = new ConcurrentBag<List<TaskNotifyContext>>();
        using var pool = new NotifyBatchPool();
        pool.EnsureLane(CreateReg("bulk", o =>
        {
            o.FlushSize = 3;
            o.FlushInterval = TimeSpan.FromSeconds(30);
            o.PoolCapacity = 100;
            o.MaxInFlight = 2;
        }, async (items, _) =>
        {
            calls.Add(items);
            return NotifyResult.Ok();
        }));

        pool.Enqueue("bulk", Ctx("pi-1", "t1"));
        pool.Enqueue("bulk", Ctx("pi-1", "t2"));
        Assert.Equal(2, pool.PendingCount);

        pool.Enqueue("bulk", Ctx("pi-2", "t3"));
        await pool.WaitDrainAsync(TimeSpan.FromSeconds(3));

        Assert.Equal(0, pool.PendingCount);
        var batches = calls.ToArray();
        Assert.Single(batches);
        Assert.Equal(3, batches[0].Count);
        Assert.Equal(new[] { "t1", "t2", "t3" }, batches[0].Select(c => c.TaskId).ToArray());
    }

    [Fact]
    public async Task Idle_window_flushes_partial_batch()
    {
        var calls = new ConcurrentBag<List<TaskNotifyContext>>();
        using var pool = new NotifyBatchPool();
        pool.EnsureLane(CreateReg("bulk", o =>
        {
            o.FlushSize = 50;
            o.FlushInterval = TimeSpan.FromMilliseconds(80);
            o.PoolCapacity = 100;
            o.MaxInFlight = 2;
            o.PeriodicInterval = TimeSpan.FromMilliseconds(40);
        }, async (items, _) =>
        {
            calls.Add(items);
            return NotifyResult.Ok();
        }));

        pool.Enqueue("bulk", Ctx("pi-1", "t1"));
        pool.Enqueue("bulk", Ctx("pi-1", "t2"));
        await pool.WaitDrainAsync(TimeSpan.FromSeconds(3));

        var batches = calls.ToArray();
        Assert.Single(batches);
        Assert.Equal(2, batches[0].Count);
    }

    [Fact]
    public async Task Same_PI_order_preserved_across_batches()
    {
        var seen = new ConcurrentQueue<string>();
        var gate = new SemaphoreSlim(0, 1);
        using var pool = new NotifyBatchPool();
        pool.EnsureLane(CreateReg("bulk", o =>
        {
            o.FlushSize = 1;
            o.FlushInterval = TimeSpan.FromSeconds(30);
            o.PoolCapacity = 100;
            o.MaxInFlight = 4;
        }, async (items, ct) =>
        {
            foreach (var item in items)
                seen.Enqueue(item.TaskId!);
            // first batch holds the PI lock until released
            if (items[0].TaskId == "t1")
                await gate.WaitAsync(ct);
            return NotifyResult.Ok();
        }));

        pool.Enqueue("bulk", Ctx("pi-a", "t1"));
        pool.Enqueue("bulk", Ctx("pi-a", "t2"));
        pool.Enqueue("bulk", Ctx("pi-b", "u1"));

        await Task.Delay(150);
        Assert.Contains("t1", seen);
        Assert.DoesNotContain("t2", seen); // same PI blocked while t1 in flight
        Assert.Contains("u1", seen); // other PI can proceed

        gate.Release();
        await pool.WaitDrainAsync(TimeSpan.FromSeconds(3));
        var arr = seen.ToArray();
        Assert.Contains("u1", arr);
        Assert.True(Array.IndexOf(arr, "t1") < Array.IndexOf(arr, "t2"), "same PI must stay ordered");
    }

    [Fact]
    public async Task Permanent_failure_does_not_retry()
    {
        var calls = 0;
        using var pool = new NotifyBatchPool();
        pool.EnsureLane(CreateReg("bulk", o =>
        {
            o.FlushSize = 1;
            o.FlushInterval = TimeSpan.FromSeconds(30);
            o.PoolCapacity = 100;
        }, async (_, _) =>
        {
            Interlocked.Increment(ref calls);
            return NotifyResult.Permanent("boom");
        }));

        pool.Enqueue("bulk", Ctx("pi-1", "t1"));
        await pool.WaitDrainAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Retryable_then_success()
    {
        var calls = 0;
        using var pool = new NotifyBatchPool();
        pool.EnsureLane(CreateReg("bulk", o =>
        {
            o.FlushSize = 1;
            o.FlushInterval = TimeSpan.FromSeconds(30);
            o.PoolCapacity = 100;
            o.PeriodicInterval = TimeSpan.FromMilliseconds(50);
        }, async (_, _) =>
        {
            var n = Interlocked.Increment(ref calls);
            if (n == 1)
                return NotifyResult.Retryable("temp");
            return NotifyResult.Ok();
        }));

        pool.Enqueue("bulk", Ctx("pi-1", "t1"));
        await pool.WaitDrainAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(2, calls);
    }

    [Fact]
    public void C32_drop_when_over_3x_capacity()
    {
        var started = new ManualResetEventSlim(false);
        var release = new ManualResetEventSlim(false);
        using var pool = new NotifyBatchPool();
        pool.EnsureLane(CreateReg("bulk", o =>
        {
            o.FlushSize = 1;
            o.FlushInterval = TimeSpan.FromSeconds(60);
            o.PoolCapacity = 2;
            o.MaxInFlight = 1;
        }, async (items, ct) =>
        {
            started.Set();
            release.Wait(ct);
            return NotifyResult.Ok();
        }));

        // Occupy flight with PI; same-PI backlog cannot enter flight window
        pool.Enqueue("bulk", Ctx("pi-same", "hold"));
        Assert.True(started.Wait(TimeSpan.FromSeconds(2)));

        for (var i = 0; i < 6; i++)
            pool.Enqueue("bulk", Ctx("pi-same", "t" + i));

        pool.Enqueue("bulk", Ctx("pi-same", "drop-me"));
        Assert.True(pool.DroppedCount >= 1);

        release.Set();
    }

    [Fact]
    public void Stage_accept_enqueues_discard_does_not()
    {
        using var pool = new NotifyBatchPool();
        pool.EnsureLane(CreateReg("bulk", o =>
        {
            o.FlushSize = 50;
            o.FlushInterval = TimeSpan.FromSeconds(30);
            o.PoolCapacity = 100;
        }, async (_, _) => NotifyResult.Ok()));

        using (var scope = NotifyBatchStageScope.Begin())
        {
            scope.Stage("bulk", Ctx("pi-1", "t1"));
            Assert.Equal(1, scope.Count);
            scope.Discard();
            Assert.Equal(0, scope.Count);
        }

        Assert.Equal(0, pool.PendingCount);

        using (var scope = NotifyBatchStageScope.Begin())
        {
            scope.Stage("bulk", Ctx("pi-1", "t2"));
            scope.AcceptToPool(pool);
        }

        Assert.Equal(1, pool.PendingCount);
    }

    [Fact]
    public void Stage_without_scope_Current_is_null()
    {
        Assert.Null(NotifyBatchStageScope.Current);
    }

    [Fact]
    public async Task Retryable_keeps_flight_key_blocks_same_PI()
    {
        var seen = new ConcurrentQueue<string>();
        var t1Attempts = 0;
        using var pool = new NotifyBatchPool();
        pool.EnsureLane(CreateReg("bulk", o =>
        {
            o.FlushSize = 1;
            o.FlushInterval = TimeSpan.FromSeconds(30);
            o.PoolCapacity = 100;
            o.MaxInFlight = 4;
            o.PeriodicInterval = TimeSpan.FromMilliseconds(50);
        }, async (items, ct) =>
        {
            foreach (var item in items)
                seen.Enqueue(item.TaskId!);
            if (items[0].TaskId == "t1" && Interlocked.Increment(ref t1Attempts) == 1)
                return NotifyResult.Retryable("temp");
            return NotifyResult.Ok();
        }));

        pool.Enqueue("bulk", Ctx("pi-a", "t1"));
        await Task.Delay(150);
        Assert.True(pool.RetryCount >= 1 || pool.InFlightCount >= 1);

        pool.Enqueue("bulk", Ctx("pi-a", "t2"));
        await Task.Delay(300);
        Assert.DoesNotContain("t2", seen); // same PI blocked while retry holds flight
        Assert.True(pool.InFlightCount >= 1);

        await pool.WaitDrainAsync(TimeSpan.FromSeconds(5));
        var arr = seen.ToArray();
        Assert.Contains("t1", arr);
        Assert.Contains("t2", arr);
        Assert.True(Array.IndexOf(arr, "t1") < Array.IndexOf(arr, "t2"));
    }

    [Fact]
    public async Task Empty_PI_items_do_not_block_each_other()
    {
        var seen = new ConcurrentQueue<string>();
        var gate = new SemaphoreSlim(0, 1);
        using var pool = new NotifyBatchPool();
        pool.EnsureLane(CreateReg("bulk", o =>
        {
            o.FlushSize = 1;
            o.FlushInterval = TimeSpan.FromSeconds(30);
            o.PoolCapacity = 100;
            o.MaxInFlight = 4;
        }, async (items, ct) =>
        {
            foreach (var item in items)
                seen.Enqueue(item.TaskId!);
            if (items[0].TaskId == "a")
                await gate.WaitAsync(ct);
            return NotifyResult.Ok();
        }));

        pool.Enqueue("bulk", Ctx(null!, "a"));
        pool.Enqueue("bulk", Ctx("", "b"));

        await Task.Delay(150);
        Assert.Contains("a", seen);
        Assert.Contains("b", seen); // tok: keys — empty PI must not mutual-exclude

        gate.Release();
        await pool.WaitDrainAsync(TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void Dropped_item_never_enqueued_does_not_persist()
    {
        var store = new CountingNotifyBatchStore();
        var started = new ManualResetEventSlim(false);
        var release = new ManualResetEventSlim(false);
        using var pool = new NotifyBatchPool();
        pool.UseStore(store);
        pool.EnsureLane(CreateReg("bulk", o =>
        {
            o.FlushSize = 1;
            o.FlushInterval = TimeSpan.FromSeconds(60);
            o.PoolCapacity = 2;
            o.MaxInFlight = 1;
        }, async (_, ct) =>
        {
            started.Set();
            release.Wait(ct);
            return NotifyResult.Ok();
        }));

        pool.Enqueue("bulk", Ctx("pi-same", "hold"));
        Assert.True(started.Wait(TimeSpan.FromSeconds(2)));

        for (var i = 0; i < 6; i++)
            pool.Enqueue("bulk", Ctx("pi-same", "t" + i));

        // 等待已入队条目的火忘 Persist 落定
        Thread.Sleep(200);
        var before = store.EnqueueCalls;
        pool.Enqueue("bulk", Ctx("pi-same", "drop-me"));
        Assert.True(pool.DroppedCount >= 1);
        Thread.Sleep(100);
        // 未入队的丢弃条不得 Persist
        Assert.Equal(before, store.EnqueueCalls);

        release.Set();
    }

    sealed class CountingNotifyBatchStore : INotifyBatchStore
    {
        public int EnqueueCalls { get; private set; }

        public Task EnqueueAsync(List<NotifyBatchStoreItem> items, CancellationToken ct)
        {
            EnqueueCalls += items?.Count ?? 0;
            return Task.CompletedTask;
        }

        public Task<List<NotifyBatchStoreItem>> DequeueAsync(int maxCount, CancellationToken ct) =>
            Task.FromResult(new List<NotifyBatchStoreItem>());

        public Task CompleteAsync(string batchToken, CancellationToken ct) => Task.CompletedTask;

        public Task<int> RecoverAsync(CancellationToken ct) => Task.FromResult(0);
    }

    static BatchNotifierRegistration CreateReg(
        string name,
        Action<NotifyBatchOptions> configure,
        Func<List<TaskNotifyContext>, CancellationToken, Task<NotifyResult>> notify)
    {
        var options = new NotifyBatchOptions
        {
            TaskKinds = new[] { TaskNotifyKind.Created, TaskNotifyKind.Completed, TaskNotifyKind.Entrusted },
        };
        configure(options);
        return new BatchNotifierRegistration
        {
            Name = name,
            Handler = new DelegateTaskNotifys(name, notify),
            Options = options.Normalized(),
            TaskKinds = options.TaskKinds,
            Match = options.Match,
        };
    }

    static TaskNotifyContext Ctx(string pi, string taskId) =>
        new()
        {
            ProcessInstanceId = pi,
            TaskId = taskId,
            Kind = TaskNotifyKind.Created,
            ProcessCode = "demo",
        };
}
