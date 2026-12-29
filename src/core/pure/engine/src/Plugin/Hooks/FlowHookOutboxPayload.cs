using System.Collections.Generic;
using sailflow.utils;

namespace sailflow.hooks
{
    /// <summary>
    /// Outbox 钩子载荷：只带可序列化快照。Kit 与事务失败字段不入队，回放后再清一次。
    /// 不依赖某一 JSON 库的 Ignore 特性。
    /// </summary>
    internal static class FlowHookOutboxPayload
    {
        /// <summary>复制入队快照。SignId / Operation 作为事件事实保留。</summary>
        internal static FlowHookContext Capture(FlowHookContext ctx)
        {
            if (ctx == null)
                return null;

            IList<FissionChange> changes = null;
            if (ctx.FissionChanges != null)
            {
                changes = new List<FissionChange>(ctx.FissionChanges.Count);
                foreach (var item in ctx.FissionChanges)
                    changes.Add(item);
            }

            return new FlowHookContext
            {
                BizChannel = ctx.BizChannel,
                BizPK = ctx.BizPK,
                ProcessId = ctx.ProcessId,
                ProcessCode = ctx.ProcessCode,
                Version = ctx.Version,
                ProcessInstanceId = ctx.ProcessInstanceId,
                ActivityId = ctx.ActivityId,
                ActivityCode = ctx.ActivityCode,
                ActivityInstanceId = ctx.ActivityInstanceId,
                ActivityBizStage = ctx.ActivityBizStage,
                ActivityBizState = ctx.ActivityBizState,
                ActivityBizCode = ctx.ActivityBizCode,
                TaskId = ctx.TaskId,
                SignId = ctx.SignId,
                SignName = ctx.SignName,
                TargetActivityIds = ctx.TargetActivityIds,
                TargetUserIds = ctx.TargetUserIds,
                TargetUserNames = ctx.TargetUserNames,
                SignForwardType = ctx.SignForwardType,
                RejectMode = ctx.RejectMode,
                Opinion = ctx.Opinion,
                Operation = ctx.Operation,
                EventType = ctx.EventType,
                CohortId = ctx.CohortId,
                ItemIds = ctx.ItemIds,
                FissionLiveCount = ctx.FissionLiveCount,
                FissionArrivedCount = ctx.FissionArrivedCount,
                FissionLiveCohortCount = ctx.FissionLiveCohortCount,
                FissionGeneration = ctx.FissionGeneration,
                FissionRejectedCount = ctx.FissionRejectedCount,
                FissionBeforeLiveCount = ctx.FissionBeforeLiveCount,
                FissionBeforeCohortCount = ctx.FissionBeforeCohortCount,
                FissionChanges = changes,
                Kit = null,
                FailureException = null,
                ExecutedStatus = null,
                FailureMessage = null,
            };
        }

        /// <summary>回放后剥掉不可信的运行时字段。身份快照保持原样。</summary>
        internal static void SanitizeReplay(FlowHookContext ctx)
        {
            if (ctx == null)
                return;
            ctx.Kit = null;
            ctx.FailureException = null;
            ctx.ExecutedStatus = null;
            ctx.FailureMessage = null;
        }
    }
}
