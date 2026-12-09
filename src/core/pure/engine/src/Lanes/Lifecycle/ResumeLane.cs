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
    /// <summary>恢复已挂起的流程实例（由 ProcessInstanceId 定位）。</summary>
    public sealed class ResumeLane : LifecycleLaneBase
    {
        readonly string _processInstanceId;

        /// <summary>
        /// 初始化 ResumeLane 的新实例。
        /// </summary>
        public ResumeLane(SailClient sail, SQLBuilder kit, FlowCommandContext context, string processInstanceId = null)
            : base(sail, kit, context)
        {
            _processInstanceId = !string.IsNullOrWhiteSpace(processInstanceId)
                ? processInstanceId
                : context?.ProcessInstanceId;
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Resume;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessResumed;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => "WF_PROCESS_RESUME_ERROR";

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out LifecycleLaneContext ctx, WfExecutedResult result)
        {
            ctx = null!;
            if (string.IsNullOrWhiteSpace(_processInstanceId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Resume_ErrorArguments;
                result.Message = "Resume requires ProcessInstanceId.";
                return false;
            }

            var processInstance = Sail.ManagerFactory.ProcessInstances.GetById(Kit, _processInstanceId);
            if (processInstance == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Resume_ErrorArguments;
                result.Message = "Resume process instance not found.";
                return false;
            }

            ctx = new LifecycleLaneContext
            {
                ProcessInstanceId = _processInstanceId,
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
            Sail.ManagerFactory.ProcessInstances.Resume(Kit, ctx.ProcessInstanceId, Context);
            result.Status = WfExecutedStatus.Success;
            result.Message = "Resume succeeded.";
            result.ProcessInstanceIdStarted = ctx.ProcessInstanceId;
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return "ResumeProcess error: " + error;
        }

        /// <summary>
        /// ApplyFailedExceptionType。
        /// </summary>
        protected override void ApplyFailedExceptionType(WfExecutedResult result, Exception e)
        {
            result.ExceptionType = WfExceptionType.Resume_RuntimeError;
        }
    }
}
