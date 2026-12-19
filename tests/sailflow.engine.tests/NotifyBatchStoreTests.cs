using sailflow.hooks;
using Xunit;

namespace sailflow.engine.tests;

public sealed class NotifyBatchStoreTests
{
    [Fact]
    public async Task Store_enqueue_complete_on_success()
    {
        var store = new InMemoryNotifyBatchStore();
        using var pool = new NotifyBatchPool();
        pool.UseStore(store);
        pool.EnsureLane(CreateReg("bulk", o =>
        {
            o.FlushSize = 1;
            o.FlushInterval = TimeSpan.FromSeconds(30);
            o.PoolCapacity = 100;
        }, async (_, _) => NotifyResult.Ok()));

        pool.Enqueue("bulk", Ctx("pi-1", "t1"));
        await pool.WaitDrainAsync(TimeSpan.FromSeconds(3));
        await WaitUntilAsync(() => store.CompletedCount >= 1, TimeSpan.FromSeconds(3));
        Assert.Equal(0, store.PendingCount);
        Assert.Equal(0, store.ProcessingCount);
    }

    [Fact]
    public async Task Recover_after_dequeue_without_complete_replays()
    {
        var store = new InMemoryNotifyBatchStore();
        await store.EnqueueAsync(
            new List<NotifyBatchStoreItem>
            {
                new()
                {
                    Token = "tok-claim",
                    NotifierName = "bulk",
                    EnqueuedAt = DateTimeOffset.UtcNow,
                    Context = Ctx("pi-1", "claimed"),
                },
            },
            CancellationToken.None);

        var claimed = await store.DequeueAsync(10, CancellationToken.None);
        Assert.Single(claimed);
        Assert.Equal(0, store.PendingCount);
        Assert.Equal(1, store.ProcessingCount);

        var recovered = await store.RecoverAsync(CancellationToken.None);
        Assert.Equal(1, recovered);
        Assert.Equal(1, store.PendingCount);
        Assert.Equal(0, store.ProcessingCount);

        var again = await store.DequeueAsync(10, CancellationToken.None);
        Assert.Single(again);
        Assert.Equal("tok-claim", again[0].Token);
    }

    [Fact]
    public async Task Recover_replays_into_pool()
    {
        var store = new InMemoryNotifyBatchStore();
        await store.EnqueueAsync(
            new List<NotifyBatchStoreItem>
            {
                new()
                {
                    Token = "tok-1",
                    NotifierName = "bulk",
                    EnqueuedAt = DateTimeOffset.UtcNow,
                    Context = Ctx("pi-1", "recovered"),
                },
            },
            CancellationToken.None);

        var calls = new List<string>();
        using var pool = new NotifyBatchPool();
        pool.UseStore(store);
        pool.EnsureLane(CreateReg("bulk", o =>
        {
            o.FlushSize = 1;
            o.FlushInterval = TimeSpan.FromMilliseconds(50);
            o.PoolCapacity = 100;
            o.PeriodicInterval = TimeSpan.FromMilliseconds(30);
        }, async (items, _) =>
        {
            foreach (var i in items)
                calls.Add(i.TaskId!);
            return NotifyResult.Ok();
        }));

        await pool.RecoverFromStoreAsync();
        await pool.WaitDrainAsync(TimeSpan.FromSeconds(3));

        Assert.Equal(1, store.RecoverCalls);
        Assert.Contains("recovered", calls);
    }

    [Fact]
    public async Task Retryable_does_not_complete_until_success()
    {
        var store = new InMemoryNotifyBatchStore();
        var n = 0;
        using var pool = new NotifyBatchPool();
        pool.UseStore(store);
        pool.EnsureLane(CreateReg("bulk", o =>
        {
            o.FlushSize = 1;
            o.FlushInterval = TimeSpan.FromSeconds(30);
            o.PoolCapacity = 100;
            o.PeriodicInterval = TimeSpan.FromMilliseconds(40);
        }, async (_, _) =>
        {
            if (Interlocked.Increment(ref n) == 1)
                return NotifyResult.Retryable("temp");
            return NotifyResult.Ok();
        }));

        pool.Enqueue("bulk", Ctx("pi-1", "t1"));
        await pool.WaitDrainAsync(TimeSpan.FromSeconds(5));
        await WaitUntilAsync(() => store.CompletedCount >= 1, TimeSpan.FromSeconds(3));
        Assert.Equal(2, n);
    }

    static async Task WaitUntilAsync(Func<bool> pred, TimeSpan timeout)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.Elapsed < timeout)
        {
            if (pred())
                return;
            await Task.Delay(20);
        }

        Assert.True(pred(), "condition not met before timeout");
    }

    static BatchNotifierRegistration CreateReg(
        string name,
        Action<NotifyBatchOptions> configure,
        Func<List<TaskNotifyContext>, CancellationToken, Task<NotifyResult>> notify)
    {
        var options = new NotifyBatchOptions
        {
            TaskKinds = new[] { TaskNotifyKind.Created },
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
