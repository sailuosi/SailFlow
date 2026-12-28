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
    /// <summary>作废当前 ProcessInstanceId 指向的流程实例并级联收口待办。</summary>
    public sealed class DiscardLane : LifecycleLaneBase
    {
        /// <summary>
        /// 初始化 DiscardLane 的新实例。
        /// </summary>
        public DiscardLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Discard;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessDiscarded;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => "WF_PROCESS_DISCARD_ERROR";

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out LifecycleLaneContext ctx, WfExecutedResult result)
        {
            ctx = null!;
            if (string.IsNullOrWhiteSpace(Context?.ProcessInstanceId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Discard_ErrorArguments;
                result.Message = "Discard requires ProcessInstanceId.";
                return false;
            }

            var pim = Sail.ManagerFactory.ProcessInstances;
            var processInstance = pim.GetById(Kit, Context.ProcessInstanceId.Trim());
            if (processInstance == null || string.IsNullOrWhiteSpace(processInstance.ProcessInstanceId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Discard_ErrorArguments;
                result.Message = "Discard process instance not found.";
                return false;
            }

            ctx = new LifecycleLaneContext
            {
                ProcessInstanceId = processInstance.ProcessInstanceId,
                ProcessInstance = processInstance,
                TaskId = Context?.TaskId,
                ActivityInstance = null
            };
            return true;
        }

        /// <summary>
        /// ExecuteCore。
        /// </summary>
        protected override void ExecuteCore(LifecycleLaneContext ctx, WfExecutedResult result)
        {
            Sail.ManagerFactory.ProcessInstances.Discard(Kit, Context);
            FissionRuntime.ClosePack(Sail, Kit, ctx.ProcessInstanceId);
            result.Status = WfExecutedStatus.Success;
            result.Message = "Discard succeeded.";
            result.ProcessInstanceIdStarted = ctx.ProcessInstance?.ProcessInstanceId;
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return "DiscardProcess error: " + error;
        }

        /// <summary>
        /// ApplyFailedExceptionType。
        /// </summary>
        protected override void ApplyFailedExceptionType(WfExecutedResult result, Exception e)
        {
            result.ExceptionType = WfExceptionType.Discard_RuntimeError;
        }
    }
}
