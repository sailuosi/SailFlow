using System;
using mooSQL.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.events;
using sailflow.factory;
using sailflow.hooks;
using sailflow.result;
using sailflow.run;
using sailflow.data;

namespace sailflow.lanes
{
    /// <summary>撤回：CreateRuntimeInstanceWithdraw → Execute；族群固化 Gate/成功 Hook。</summary>
    public sealed class WithdrawLane : TransitionLaneBase
    {
        /// <summary>
        /// 初始化 WithdrawLane 的新实例。
        /// </summary>
        public WithdrawLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Withdraw;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessWithdrawn;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => WfDefine.WF_PROCESS_WITHDRAW_ERROR;
        protected override bool RequireOpenTask => false;

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out TransitionLaneContext ctx, ref WfExecutedResult result)
        {
            ctx = null!;
            var runtime = Sail.RuntimeFactory.CreateRuntimeInstanceWithdraw(Context, Kit, ref result);
            if (result.Status == WfExecutedStatus.Exception || runtime == null)
                return false;

            ctx = ToContext(runtime);
            // Gate / 成功 Hook 对准被撤回的已办，而不是下一岗打开待办
            if (!string.IsNullOrWhiteSpace(Context?.TaskId))
            {
                var done = Sail.ManagerFactory.Tasks.GetTaskView(Kit, Context.TaskId);
                ActivityInstanceEntity withdrawnAi = ctx.RunningActivityInstance;
                if (done != null && !string.IsNullOrWhiteSpace(done.ActivityInstanceId))
                {
                    var ai = Sail.ManagerFactory.Activities.GetById(Kit, done.ActivityInstanceId);
                    if (ai != null)
                        withdrawnAi = ai;
                }

                ctx = new TransitionLaneContext
                {
                    ProcessInstanceId = ctx.ProcessInstanceId,
                    RunningActivityInstance = withdrawnAi,
                    TaskId = Context.TaskId,
                    Runtime = runtime
                };
            }
            return true;
        }

        /// <summary>
        /// ExecuteCore。
        /// </summary>
        protected override void ExecuteCore(TransitionLaneContext ctx, WfExecutedResult result)
        {
            ExecuteRuntimeAndCopyResult(ctx, result);
            FissionRuntime.AfterWithdraw(Sail, Kit, Context, result);
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return Sail.Messages.GetEngineMessage("workflowservice.withdrawprocess.error", error);
        }
    }
}
