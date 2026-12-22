using sailflow.hooks;
using Xunit;

namespace sailflow.engine.tests;

public sealed class TasksNotifyContextTests
{
    [Fact]
    public void FromItems_copies_header_from_first_and_clones_items()
    {
        var first = Ctx("pi-1", "t1", TaskNotifyKind.Cancelled);
        var second = Ctx("pi-1", "t2", TaskNotifyKind.Created);
        var batch = TasksNotifyContext.FromItems(new[] { first, second });

        Assert.Equal("pi-1", batch.ProcessInstanceId);
        Assert.Equal("leave", batch.ProcessCode);
        Assert.Equal(2, batch.Items.Count);
        Assert.Equal("t1", batch.Items[0].TaskId);
        Assert.NotSame(first, batch.Items[0]);

        first.TaskId = "mutated";
        Assert.Equal("t1", batch.Items[0].TaskId);
    }

    [Fact]
    public void FromSingle_is_count_one()
    {
        var batch = TasksNotifyContext.FromSingle(Ctx("pi-1", "t1", TaskNotifyKind.Created));
        Assert.Single(batch.Items);
        Assert.Equal("t1", batch.Items[0].TaskId);
    }

    [Fact]
    public void SplitByProcessInstance_keeps_order_and_splits_subprocess()
    {
        var items = new[]
        {
            Ctx("parent", "t1", TaskNotifyKind.Completed),
            Ctx("child", "t2", TaskNotifyKind.Created),
            Ctx("parent", "t3", TaskNotifyKind.Created),
            Ctx("child", "t4", TaskNotifyKind.Completed),
        };

        var batches = TasksNotifyContext.SplitByProcessInstance(items);
        Assert.Equal(2, batches.Count);
        Assert.Equal("parent", batches[0].ProcessInstanceId);
        Assert.Equal(new[] { "t1", "t3" }, batches[0].Items.Select(i => i.TaskId).ToArray());
        Assert.Equal("child", batches[1].ProcessInstanceId);
        Assert.Equal(new[] { "t2", "t4" }, batches[1].Items.Select(i => i.TaskId).ToArray());
    }

    [Fact]
    public void SplitByProcessInstance_same_handle_stays_one_batch()
    {
        var items = new[]
        {
            Ctx("pi-run", "closed", TaskNotifyKind.Cancelled),
            Ctx("pi-run", "peer", TaskNotifyKind.Cancelled),
            Ctx("pi-run", "next-a", TaskNotifyKind.Created),
            Ctx("pi-run", "next-b", TaskNotifyKind.Created),
        };

        var batches = TasksNotifyContext.SplitByProcessInstance(items);
        Assert.Single(batches);
        Assert.Equal(4, batches[0].Items.Count);
    }

    [Fact]
    public void ReadNotifyPayload_accepts_batch_and_legacy_flat()
    {
        var batchJson = System.Text.Json.JsonSerializer.Serialize(
            TasksNotifyContext.FromItems(new[]
            {
                Ctx("pi-1", "t1", TaskNotifyKind.Cancelled),
                Ctx("pi-1", "t2", TaskNotifyKind.Created),
            }));
        var batch = ReadNotifyPayload(batchJson);
        Assert.Equal(2, batch.Items.Count);

        var legacyJson = System.Text.Json.JsonSerializer.Serialize(Ctx("pi-1", "t9", TaskNotifyKind.Created));
        var wrapped = ReadNotifyPayload(legacyJson);
        Assert.Single(wrapped.Items);
        Assert.Equal("t9", wrapped.Items[0].TaskId);
        Assert.Equal(TaskNotifyKind.Created, wrapped.Items[0].Kind);
        Assert.Equal("pi-1", wrapped.ProcessInstanceId);
    }

    [Fact]
    public void ReadNotifyPayload_newtonsoft_legacy_flat()
    {
        var legacyJson = Newtonsoft.Json.JsonConvert.SerializeObject(Ctx("pi-2", "t8", TaskNotifyKind.Completed));
        var asBatch = Newtonsoft.Json.JsonConvert.DeserializeObject<TasksNotifyContext>(legacyJson);
        Assert.True(asBatch?.Items == null || asBatch.Items.Count == 0);

        var single = Newtonsoft.Json.JsonConvert.DeserializeObject<TaskNotifyContext>(legacyJson);
        Assert.Equal("t8", single!.TaskId);
        var wrapped = TasksNotifyContext.FromSingle(single);
        Assert.Single(wrapped.Items);
        Assert.Equal(TaskNotifyKind.Completed, wrapped.Items[0].Kind);
    }

    static TasksNotifyContext ReadNotifyPayload(string json)
    {
        var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var batch = System.Text.Json.JsonSerializer.Deserialize<TasksNotifyContext>(json, options);
        if (batch?.Items != null && batch.Items.Count > 0)
            return batch;

        var single = System.Text.Json.JsonSerializer.Deserialize<TaskNotifyContext>(json, options);
        Assert.NotNull(single);
        return TasksNotifyContext.FromSingle(single!);
    }

    static TaskNotifyContext Ctx(string pi, string taskId, TaskNotifyKind kind) =>
        new()
        {
            ProcessInstanceId = pi,
            ProcessCode = "leave",
            ProcessId = "p1",
            TaskId = taskId,
            Kind = kind,
            SignId = "u1",
        };
}
