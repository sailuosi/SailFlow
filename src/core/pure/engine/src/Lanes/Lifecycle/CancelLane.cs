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
    /// <summary>取消运行中的流程实例（按 BizPK+ProcessId+Version 定位，同旧 PIM.Cancel）。</summary>
    public sealed class CancelLane : LifecycleLaneBase
    {
        /// <summary>
        /// 初始化 CancelLane 的新实例。
        /// </summary>
        public CancelLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Cancel;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessCanceled;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => "WF_PROCESS_CANCEL_ERROR";

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out LifecycleLaneContext ctx, WfExecutedResult result)
        {
            ctx = null!;
            if (string.IsNullOrWhiteSpace(Context?.BizPK)
                || string.IsNullOrWhiteSpace(Context?.ProcessId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Cancel_ErrorArguments;
                result.Message = "Cancel requires BizPK and ProcessId.";
                return false;
            }

            var pim = Sail.ManagerFactory.ProcessInstances;
            var processInstance = pim.GetProcessInstanceLatest(Kit, Context.BizPK, Context.ProcessId, Context.Version);
            if (processInstance == null || string.IsNullOrWhiteSpace(processInstance.ProcessInstanceId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Cancel_ErrorArguments;
                result.Message = "Cancel process instance not found.";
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
            Sail.ManagerFactory.ProcessInstances.Cancel(Kit, Context);
            result.Status = WfExecutedStatus.Success;
            result.Message = "Cancel succeeded.";
            result.ProcessInstanceIdStarted = ctx.ProcessInstanceId;
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return "CancelProcess error: " + error;
        }

        /// <summary>
        /// ApplyFailedExceptionType。
        /// </summary>
        protected override void ApplyFailedExceptionType(WfExecutedResult result, Exception e)
        {
            result.ExceptionType = WfExceptionType.Cancel_RuntimeError;
        }
    }
}
