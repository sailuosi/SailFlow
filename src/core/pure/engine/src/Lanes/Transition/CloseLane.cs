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
    /// <summary>关闭：填 End 办理人 → CreateRuntimeInstanceClose → Execute。</summary>
    public sealed class CloseLane : TransitionLaneBase
    {
        /// <summary>
        /// 初始化 CloseLane 的新实例。
        /// </summary>
        public CloseLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Close;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessClosed;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => WfDefine.WF_PROCESS_CLOSE_ERROR;

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out TransitionLaneContext ctx, ref WfExecutedResult result)
        {
            ctx = null!;
            Context.NextActivityPerformers = TransitionNextPerformers.Fill(Sail, Context, JumpOptionEnum.End, Kit);
            var runtime = Sail.RuntimeFactory.CreateRuntimeInstanceClose(Context, Kit, ref result);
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
            return Sail.Messages.GetEngineMessage("workflowservice.closeprocess.error", error);
        }
    }
}
