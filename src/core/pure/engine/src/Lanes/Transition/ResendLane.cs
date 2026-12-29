using System;
using mooSQL.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.events;
using sailflow.factory;
using sailflow.hooks;
using sailflow.result;
using sailflow.run;

namespace sailflow.lanes
{
    /// <summary>
    /// 返送：CreateRuntimeInstanceResend → Execute；族群固化 Gate 与成功 Hook。
    /// </summary>
    public sealed class ResendLane : TransitionLaneBase
    {
        /// <summary>
        /// 初始化 ResendLane 的新实例。
        /// </summary>
        public ResendLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Resend;
        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessResent;
        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => WfDefine.WF_PROCESS_RESEND_ERROR;

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out TransitionLaneContext ctx, ref WfExecutedResult result)
        {
            ctx = null!;
            var runtime = Sail.RuntimeFactory.CreateRuntimeInstanceResend(Context, Kit, ref result);
            if (result.Status == WfExecutedStatus.Exception || runtime == null)
                return false;
            ctx = ToContext(runtime);
            return true;
        }

        /// <summary>
        /// ExecuteCore。
        /// </summary>
        protected override void ExecuteCore(TransitionLaneContext ctx, WfExecutedResult result)
        {
            if (!FissionRuntime.TryGateHandle(Sail, Kit, Context, ctx.RunningActivityInstance, result))
                return;
            if (FissionRuntime.TrySplitAndHandle(Sail, Kit, Context, ctx.RunningActivityInstance, "Resend", result))
                return;
            ExecuteRuntimeAndCopyResult(ctx, result);
            FissionRuntime.AfterResend(Sail, Kit, Context, ctx.RunningActivityInstance, result);
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var frame = FlattenExceptionFrames(e);
            var error = string.IsNullOrEmpty(frame) ? (e.InnerException?.Message ?? e.Message) : frame;
            return Sail.Messages.GetEngineMessage("workflowservice.resendprocess.error", error);
        }

        static string FlattenExceptionFrames(Exception e)
        {
            if (e == null) return null;
            var parts = new System.Collections.Generic.List<string>();
            for (var cur = e; cur != null; cur = cur.InnerException)
            {
                parts.Add(cur.GetType().Name + ": " + cur.Message);
                if (cur.StackTrace == null) continue;
                foreach (var line in cur.StackTrace.Split('\n'))
                {
                    var t = line.Trim();
                    if (t.Contains("sailflow", StringComparison.OrdinalIgnoreCase))
                    {
                        parts.Add(t);
                        break;
                    }
                }
            }
            return string.Join(" | ", parts);
        }
    }
}
