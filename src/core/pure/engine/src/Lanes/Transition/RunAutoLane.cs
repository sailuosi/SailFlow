using System;
using mooSQL.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.events;
using sailflow.factory;
using sailflow.hooks;
using sailflow.result;

namespace sailflow.lanes
{
    /// <summary>
    /// 自动推进：CreateRuntimeInstanceRunAuto →（无 Gate）→ Execute → OnProcessContinued。
    /// 保留旧语义：不走 Gate；Operation 仍为 <see cref="FlowOperation.Run"/>。
    /// </summary>
    public sealed class RunAutoLane : TransitionLaneBase
    {
        /// <summary>
        /// 初始化 RunAutoLane 的新实例。
        /// </summary>
        public RunAutoLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Run;
        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessContinued;
        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => WfDefine.WF_PROCESS_RUN_ERROR;
        /// <summary>
        /// 获取或设置 SkipGate。
        /// </summary>
        protected override bool SkipGate => true;
        protected override bool RequireOpenTask => false;

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out TransitionLaneContext ctx, ref WfExecutedResult result)
        {
            ctx = null!;
            var runtime = Sail.RuntimeFactory.CreateRuntimeInstanceRunAuto(Context, Kit, ref result);
            if (result.Status == WfExecutedStatus.Exception || runtime == null)
                return false;
            ctx = ToContext(runtime);
            return true;
        }

        /// <summary>
        /// ExecuteCore。
        /// </summary>
        protected override void ExecuteCore(TransitionLaneContext ctx, WfExecutedResult result)
            => ExecuteRuntimeAndCopyResult(ctx, result);

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return Sail.Messages.GetEngineMessage("workflowservice.runprocess.error", error);
        }
    }
}
