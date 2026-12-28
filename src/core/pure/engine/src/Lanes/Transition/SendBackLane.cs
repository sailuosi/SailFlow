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
    /// <summary>退回：CreateRuntimeInstanceSendBack → Execute；族群固化 Gate/成功 Hook。</summary>
    public sealed class SendBackLane : TransitionLaneBase
    {
        /// <summary>
        /// 初始化 SendBackLane 的新实例。
        /// </summary>
        public SendBackLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.SendBack;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessSendBacked;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => WfDefine.WF_PROCESS_SENDBACK_ERROR;

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out TransitionLaneContext ctx, ref WfExecutedResult result)
        {
            ctx = null!;
            var runtime = Sail.RuntimeFactory.CreateRuntimeInstanceSendBack(Context, Kit, ref result);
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
            if (FissionRuntime.TrySplitAndHandle(Sail, Kit, Context, ctx.RunningActivityInstance, "SendBack", result))
                return;
            ExecuteRuntimeAndCopyResult(ctx, result);
            FissionRuntime.AfterSendBack(Sail, Kit, Context, ctx.RunningActivityInstance, result);
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return Sail.Messages.GetEngineMessage("workflowservice.sendbackprocess.error", error);
        }
    }
}
