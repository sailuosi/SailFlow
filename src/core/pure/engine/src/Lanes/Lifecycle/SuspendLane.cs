using System;
using mooSQL.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.data;
using sailflow.events;
using sailflow.factory;
using sailflow.hooks;
using sailflow.result;

namespace sailflow.lanes
{
    /// <summary>挂起运行中的流程实例（由待办 TaskId 定位实例）。</summary>
    public sealed class SuspendLane : LifecycleLaneBase
    {
        readonly string _taskId;

        /// <summary>
        /// 初始化 SuspendLane 的新实例。
        /// </summary>
        public SuspendLane(SailClient sail, SQLBuilder kit, FlowCommandContext context, string taskId = null)
            : base(sail, kit, context)
        {
            _taskId = !string.IsNullOrWhiteSpace(taskId) ? taskId : context?.TaskId;
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Suspend;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessSuspended;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => "WF_PROCESS_SUSPEND_ERROR";

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out LifecycleLaneContext ctx, WfExecutedResult result)
        {
            ctx = null!;
            if (string.IsNullOrWhiteSpace(_taskId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Suspend_ErrorArguments;
                result.Message = "Suspend requires TaskId.";
                return false;
            }

            var task = Sail.ManagerFactory.Tasks.GetTask(Kit, _taskId);
            if (task == null || string.IsNullOrWhiteSpace(task.ProcessInstanceId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Suspend_ErrorArguments;
                result.Message = "Suspend task not found.";
                return false;
            }

            if (!HandleCommandGuard.TryMatchProcessInstance(
                    Sail,
                    Context,
                    task.ProcessInstanceId,
                    result))
                return false;

            var pim = Sail.ManagerFactory.ProcessInstances;
            var processInstance = pim.GetById(Kit, task.ProcessInstanceId);
            ActivityInstanceEntity activityInstance = null;
            if (!string.IsNullOrWhiteSpace(task.ActivityInstanceId))
                activityInstance = Sail.ManagerFactory.Activities.GetById(Kit, task.ActivityInstanceId);

            ctx = new LifecycleLaneContext
            {
                ProcessInstanceId = task.ProcessInstanceId,
                ProcessInstance = processInstance,
                TaskId = _taskId,
                ActivityInstance = activityInstance
            };
            return true;
        }

        /// <summary>
        /// ExecuteCore。
        /// </summary>
        protected override void ExecuteCore(LifecycleLaneContext ctx, WfExecutedResult result)
        {
            Sail.ManagerFactory.ProcessInstances.Suspend(Kit, ctx.ProcessInstanceId, Context);
            result.Status = WfExecutedStatus.Success;
            result.Message = "Suspend succeeded.";
            result.ProcessInstanceIdStarted = ctx.ProcessInstanceId;
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return "SuspendProcess error: " + error;
        }

        /// <summary>
        /// ApplyFailedExceptionType。
        /// </summary>
        protected override void ApplyFailedExceptionType(WfExecutedResult result, Exception e)
        {
            result.ExceptionType = WfExceptionType.Suspend_RuntimeError;
        }
    }
}
