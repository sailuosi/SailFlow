using System.Collections.Concurrent;
using sailflow.result;
using sailflow.service;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

public sealed class BulkExecuteSchedulerTests
{
    [Fact]
    public async Task Same_PI_runs_serially()
    {
        var depth = 0;
        var maxDepth = 0;
        var gate = new object();

        var items = new List<FlowCommandContext>
        {
            Ctx("pi-1", "t1"),
            Ctx("pi-1", "t2"),
            Ctx("pi-1", "t3"),
        };

        var result = await BulkExecuteScheduler.RunAsync(
            items,
            new BulkExecuteOptions { MaxDegree = 4 },
            async (ctx, ct) =>
            {
                lock (gate)
                {
                    depth++;
                    if (depth > maxDepth)
                        maxDepth = depth;
                }

                await Task.Delay(40, ct);

                lock (gate)
                    depth--;

                return Ok();
            });

        Assert.Equal(3, result.SuccessCount);
        Assert.Equal(1, maxDepth);
    }

    [Fact]
    public async Task Different_PI_can_run_in_parallel()
    {
        var depth = 0;
        var maxDepth = 0;
        var gate = new object();

        var items = new List<FlowCommandContext>
        {
            Ctx("pi-a", "t1"),
            Ctx("pi-b", "t2"),
            Ctx("pi-c", "t3"),
        };

        var result = await BulkExecuteScheduler.RunAsync(
            items,
            new BulkExecuteOptions { MaxDegree = 3 },
            async (ctx, ct) =>
            {
                lock (gate)
                {
                    depth++;
                    if (depth > maxDepth)
                        maxDepth = depth;
                }

                await Task.Delay(80, ct);

                lock (gate)
                    depth--;

                return Ok();
            });

        Assert.Equal(3, result.SuccessCount);
        Assert.True(maxDepth >= 2, "cross-PI should overlap when MaxDegree>1");
    }

    [Fact]
    public async Task SerializeByProcessCode_serializes_across_PIs()
    {
        var depth = 0;
        var maxDepth = 0;
        var gate = new object();

        var items = new List<FlowCommandContext>
        {
            Ctx("pi-a", "t1", "leave"),
            Ctx("pi-b", "t2", "leave"),
            Ctx("pi-c", "t3", "leave"),
        };

        var result = await BulkExecuteScheduler.RunAsync(
            items,
            new BulkExecuteOptions { MaxDegree = 4, SerializeByProcessCode = true },
            async (ctx, ct) =>
            {
                lock (gate)
                {
                    depth++;
                    if (depth > maxDepth)
                        maxDepth = depth;
                }

                await Task.Delay(40, ct);

                lock (gate)
                    depth--;

                return Ok();
            });

        Assert.Equal(3, result.SuccessCount);
        Assert.Equal(1, maxDepth);
    }

    [Fact]
    public async Task Partial_success_keeps_item_ledger()
    {
        var items = new List<FlowCommandContext>
        {
            Ctx("pi-1", "ok"),
            null!,
            Ctx("pi-2", "fail"),
        };

        var result = await BulkExecuteScheduler.RunAsync(
            items,
            new BulkExecuteOptions { MaxDegree = 1 },
            (ctx, _) =>
            {
                if (ctx.TaskId == "fail")
                {
                    return Task.FromResult(new WfExecutedResult
                    {
                        Status = WfExecutedStatus.Failed,
                        ReasonCode = "BizReject",
                        Message = "nope",
                    });
                }

                return Task.FromResult(Ok());
            });

        Assert.Equal(3, result.Items.Count);
        Assert.Equal(BulkItemStatus.Success, result.Items[0].Status);
        Assert.Equal(BulkItemStatus.Skip, result.Items[1].Status);
        Assert.Equal("NullItem", result.Items[1].ReasonCode);
        Assert.Equal(BulkItemStatus.Failed, result.Items[2].Status);
        Assert.Equal("BizReject", result.Items[2].ReasonCode);
        Assert.Equal(1, result.SuccessCount);
        Assert.Equal(1, result.FailedCount);
        Assert.Equal(1, result.SkipCount);
    }

    [Fact]
    public async Task Transfer_pilot_dispatch_order_preserves_input_index()
    {
        var seen = new ConcurrentQueue<string>();
        var items = new List<FlowCommandContext>
        {
            Ctx("pi-1", "a"),
            Ctx("pi-1", "b"),
            Ctx("pi-2", "c"),
        };

        var result = await BulkExecuteScheduler.RunAsync(
            items,
            new BulkExecuteOptions { MaxDegree = 1 },
            (ctx, _) =>
            {
                seen.Enqueue(ctx.TaskId!);
                return Task.FromResult(Ok());
            });

        Assert.Equal(3, result.SuccessCount);
        // MaxDegree=1：组并行度为 1，组按完成序不定；同 PI 内须 a 先于 b
        var arr = seen.ToArray();
        Assert.True(Array.IndexOf(arr, "a") < Array.IndexOf(arr, "b"));
        Assert.All(result.Items, i => Assert.Equal(i.Index, result.Items.IndexOf(i)));
    }

    [Fact]
    public void Serial_key_empty_pi_isolates_by_index()
    {
        var a = new BulkExecuteScheduler.IndexedItem(0, new FlowCommandContext());
        var b = new BulkExecuteScheduler.IndexedItem(1, new FlowCommandContext());
        Assert.NotEqual(
            BulkExecuteScheduler.ResolveSerialKey(a, false),
            BulkExecuteScheduler.ResolveSerialKey(b, false));
    }

    static FlowCommandContext Ctx(string pi, string taskId, string processCode = "demo") =>
        new()
        {
            ProcessInstanceId = pi,
            TaskId = taskId,
            ProcessCode = processCode,
        };

    static WfExecutedResult Ok() =>
        new() { Status = WfExecutedStatus.Success, Message = "ok" };
}
