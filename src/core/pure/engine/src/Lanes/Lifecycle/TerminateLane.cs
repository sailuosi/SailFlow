using System;
using mooSQL.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.data;
using sailflow.events;
using sailflow.factory;
using sailflow.hooks;
using sailflow.result;
using sailflow.run;

namespace sailflow.lanes
{
    /// <summary>终止流程实例（ProcessInstanceId 或 BizPK+ProcessId+Version；级联收口待办）。</summary>
    public sealed class TerminateLane : LifecycleLaneBase
    {
        /// <summary>
        /// 初始化 TerminateLane 的新实例。
        /// </summary>
        public TerminateLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Terminate;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessTerminated;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => "WF_PROCESS_TERMINATE_ERROR";

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out LifecycleLaneContext ctx, WfExecutedResult result)
        {
            ctx = null!;
            var pim = Sail.ManagerFactory.ProcessInstances;
            ProcessInstanceEntity processInstance;
            if (!string.IsNullOrWhiteSpace(Context?.ProcessInstanceId))
                processInstance = pim.GetById(Kit, Context.ProcessInstanceId);
            else if (!string.IsNullOrWhiteSpace(Context?.BizPK) && !string.IsNullOrWhiteSpace(Context?.ProcessId))
                processInstance = pim.GetProcessInstanceLatest(Kit, Context.BizPK, Context.ProcessId, Context.Version);
            else
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Terminate_ErrorArguments;
                result.Message = "Terminate requires ProcessInstanceId or BizPK+ProcessId.";
                return false;
            }

            if (processInstance == null || string.IsNullOrWhiteSpace(processInstance.ProcessInstanceId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Terminate_ErrorArguments;
                result.Message = "Terminate process instance not found.";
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
            // PIM 内级联 Cancelled Notifier；命令级 OnProcessTerminated 仍由族基类 Hook
            Sail.ManagerFactory.ProcessInstances.Terminate(Kit, ctx.ProcessInstance, Context);
            FissionRuntime.ClosePack(Sail, Kit, ctx.ProcessInstanceId);
            FissionRuntime.PropagateRejectedChild(Sail, Kit, ctx.ProcessInstance, Context);
            result.Status = WfExecutedStatus.Success;
            result.Message = "Terminate succeeded.";
            result.ProcessInstanceIdStarted = ctx.ProcessInstanceId;
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return "TerminateProcess error: " + error;
        }

        /// <summary>
        /// ApplyFailedExceptionType。
        /// </summary>
        protected override void ApplyFailedExceptionType(WfExecutedResult result, Exception e)
        {
            result.ExceptionType = WfExceptionType.Terminate_RuntimeError;
        }
    }
}
