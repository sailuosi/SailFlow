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
    /// <summary>跳转：按 JumpOption 填办理人 → CreateRuntimeInstanceJump → Execute。</summary>
    public sealed class JumpLane : TransitionLaneBase
    {
        readonly JumpOptionEnum _jumpOption;

        /// <summary>
        /// 初始化 JumpLane 的新实例。
        /// </summary>
        public JumpLane(SailClient sail, SQLBuilder kit, FlowCommandContext context, JumpOptionEnum jumpOption = JumpOptionEnum.Default)
            : base(sail, kit, context)
        {
            _jumpOption = jumpOption;
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Jump;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessJumped;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => WfDefine.WF_PROCESS_JUMP_ERROR;

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out TransitionLaneContext ctx, ref WfExecutedResult result)
        {
            ctx = null!;
            Context.NextActivityPerformers = TransitionNextPerformers.Fill(Sail, Context, _jumpOption, Kit);
            var runtime = Sail.RuntimeFactory.CreateRuntimeInstanceJump(Context, Kit, ref result);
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
            if (Context.ItemDecisions != null && Context.ItemDecisions.Count > 0)
            {
                result.Status = WfExecutedStatus.Failed;
                result.ValidationCode = "FissionDecisionConflict";
                result.Message = "跳转只允许整群办理，不能提交明细结论。";
                return;
            }
            ExecuteRuntimeAndCopyResult(ctx, result);
            FissionRuntime.AfterJump(Sail, Kit, Context, ctx.RunningActivityInstance, result);
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return Sail.Messages.GetEngineMessage("workflowservice.jumpprocess.error", error);
        }
    }
}
