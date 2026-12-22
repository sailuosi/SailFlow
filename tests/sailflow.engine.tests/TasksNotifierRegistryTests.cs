using System.Collections.Concurrent;
using sailflow.hooks;
using sailflow.hosting;
using Xunit;

namespace sailflow.engine.tests;

public sealed class TasksNotifierRegistryTests
{
    [Fact]
    public void AddNotifier_also_registers_adapted_tasks_notifier()
    {
        var client = new SailClient();
        client.addNotifier(new RecordingSingleNotifier("mail"), o =>
        {
            o.TaskKinds = new[] { TaskNotifyKind.Created, TaskNotifyKind.Cancelled };
        });

        var tasks = Assert.Single(client.Capabilities.TasksNotifiers);
        Assert.Equal("mail", tasks.Name);
        Assert.NotNull(tasks.SingleHandler);
        Assert.IsType<SingleTaskNotifierAdapter>(tasks.Handler);
    }

    [Fact]
    public void AddTasksNotifier_registers_batch_handler_without_single_adapter()
    {
        var client = new SailClient();
        client.addTasksNotifier(new RecordingTasksNotifier("portal"), o =>
        {
            o.TaskKinds = new[] { TaskNotifyKind.Created };
        });

        var tasks = Assert.Single(client.Capabilities.TasksNotifiers);
        Assert.Equal("portal", tasks.Name);
        Assert.Null(tasks.SingleHandler);
        Assert.Empty(client.Capabilities.Notifiers);
    }

    [Fact]
    public async Task Single_adapter_unpacks_items()
    {
        var seen = new ConcurrentQueue<string>();
        var inner = new RecordingSingleNotifier("mail", ctx => seen.Enqueue(ctx.TaskId + ":" + ctx.Kind));
        var adapter = new SingleTaskNotifierAdapter(inner);
        var batch = TasksNotifyContext.FromItems(new[]
        {
            new TaskNotifyContext { TaskId = "t1", Kind = TaskNotifyKind.Cancelled, ProcessInstanceId = "pi" },
            new TaskNotifyContext { TaskId = "t2", Kind = TaskNotifyKind.Created, ProcessInstanceId = "pi" },
        });

        await adapter.NotifyAsync(batch, CancellationToken.None);

        Assert.Equal(new[] { "t1:Cancelled", "t2:Created" }, seen.ToArray());
    }

    [Fact]
    public void StageActionItem_discard_clears_and_snapshot_is_clone()
    {
        using var scope = NotifyBatchStageScope.Begin();
        var src = new TaskNotifyContext { TaskId = "t1", ProcessInstanceId = "pi", Kind = TaskNotifyKind.Created };
        scope.StageActionItem(src);
        Assert.Equal(1, scope.ActionCount);

        src.TaskId = "mutated";
        var snap = scope.SnapshotActionItems();
        Assert.Equal("t1", snap[0].TaskId);

        scope.Discard();
        Assert.Equal(0, scope.ActionCount);
    }

    sealed class RecordingSingleNotifier : ITaskNotifier
    {
        readonly Action<TaskNotifyContext>? _onNotify;

        public RecordingSingleNotifier(string name, Action<TaskNotifyContext>? onNotify = null)
        {
            Name = name;
            _onNotify = onNotify;
        }

        public string Name { get; }

        public Task NotifyAsync(TaskNotifyContext ctx, CancellationToken ct)
        {
            _onNotify?.Invoke(ctx);
            return Task.CompletedTask;
        }
    }

    sealed class RecordingTasksNotifier : ITasksNotifier
    {
        public RecordingTasksNotifier(string name) => Name = name;
        public string Name { get; }
        public Task NotifyAsync(TasksNotifyContext ctx, CancellationToken ct) => Task.CompletedTask;
    }
}
