using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using sailflow.result;
using sailflow.utils;

namespace sailflow.service
{
    /// <summary>
    /// 办理壳调度：同 PI（或可选同流程定义）组内串行；组间有限并行（C27）。
    /// 可注入 execute 便于单测。
    /// </summary>
    public static class BulkExecuteScheduler
    {
        /// <summary>按 Options 分组调度；<paramref name="execute"/> 为单笔办理（通常走 XxxProcessAsync）。</summary>
        public static async Task<BulkExecutedResult> RunAsync(
            List<FlowCommandContext> items,
            BulkExecuteOptions opts,
            Func<FlowCommandContext, CancellationToken, Task<WfExecutedResult>> execute,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(execute);
            opts ??= new BulkExecuteOptions();
            var maxDegree = opts.MaxDegree < 1 ? 1 : opts.MaxDegree;

            if (items == null || items.Count == 0)
                return new BulkExecutedResult { Items = new List<BulkItemResult>() };

            var slots = new BulkItemResult[items.Count];
            var work = new List<IndexedItem>(items.Count);
            for (var i = 0; i < items.Count; i++)
            {
                var ctx = items[i];
                if (ctx == null)
                {
                    slots[i] = new BulkItemResult
                    {
                        Index = i,
                        Status = BulkItemStatus.Skip,
                        ReasonCode = "NullItem",
                        Message = "FlowCommandContext is null.",
                    };
                    continue;
                }

                work.Add(new IndexedItem(i, ctx));
            }

            var groups = work
                .GroupBy(w => ResolveSerialKey(w, opts.SerializeByProcessCode))
                .ToList();

            await Parallel.ForEachAsync(
                groups,
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = maxDegree,
                    CancellationToken = cancellationToken,
                },
                async (group, ct) =>
                {
                    foreach (var item in group.OrderBy(g => g.Index))
                    {
                        ct.ThrowIfCancellationRequested();
                        slots[item.Index] = await ExecuteOneAsync(item, execute, ct).ConfigureAwait(false);
                    }
                }).ConfigureAwait(false);

            return new BulkExecutedResult { Items = slots.ToList() };
        }

        static async Task<BulkItemResult> ExecuteOneAsync(
            IndexedItem item,
            Func<FlowCommandContext, CancellationToken, Task<WfExecutedResult>> execute,
            CancellationToken ct)
        {
            try
            {
                var result = await execute(item.Context, ct).ConfigureAwait(false);
                return Map(item, result);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return new BulkItemResult
                {
                    Index = item.Index,
                    ProcessInstanceId = item.Context.ProcessInstanceId,
                    TaskId = item.Context.TaskId,
                    Status = BulkItemStatus.Failed,
                    ReasonCode = "Exception",
                    Message = ex.Message,
                };
            }
        }

        static BulkItemResult Map(IndexedItem item, WfExecutedResult result)
        {
            if (result == null)
            {
                return new BulkItemResult
                {
                    Index = item.Index,
                    ProcessInstanceId = item.Context.ProcessInstanceId,
                    TaskId = item.Context.TaskId,
                    Status = BulkItemStatus.Failed,
                    ReasonCode = "NullResult",
                    Message = "WfExecutedResult is null.",
                };
            }

            if (result.Status == WfExecutedStatus.Success)
            {
                return new BulkItemResult
                {
                    Index = item.Index,
                    ProcessInstanceId = item.Context.ProcessInstanceId,
                    TaskId = item.Context.TaskId,
                    Status = BulkItemStatus.Success,
                    Message = result.Message,
                };
            }

            return new BulkItemResult
            {
                Index = item.Index,
                ProcessInstanceId = item.Context.ProcessInstanceId,
                TaskId = item.Context.TaskId,
                Status = BulkItemStatus.Failed,
                ReasonCode = FirstNonEmpty(result.ValidationCode, result.ReasonCode, result.ExceptionType),
                Message = result.Message,
            };
        }

        /// <summary>串行键：可选同流程定义；否则同 PI；空 PI 按条隔离以免误串。</summary>
        internal static string ResolveSerialKey(IndexedItem item, bool serializeByProcessCode)
        {
            if (serializeByProcessCode)
            {
                var def = FirstNonEmpty(item.Context.ProcessCode, item.Context.ProcessId);
                if (!string.IsNullOrEmpty(def))
                    return "def:" + def;
            }

            var pi = item.Context.ProcessInstanceId;
            if (!string.IsNullOrEmpty(pi))
                return "pi:" + pi;

            return "idx:" + item.Index;
        }

        static string FirstNonEmpty(params string[] values)
        {
            if (values == null)
                return null;
            foreach (var v in values)
            {
                if (!string.IsNullOrWhiteSpace(v))
                    return v;
            }

            return null;
        }

        internal readonly struct IndexedItem
        {
            public IndexedItem(int index, FlowCommandContext context)
            {
                Index = index;
                Context = context;
            }

            public int Index { get; }
            public FlowCommandContext Context { get; }
        }
    }
}
