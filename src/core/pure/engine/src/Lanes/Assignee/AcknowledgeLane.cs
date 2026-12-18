using System;
using mooSQL.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.events;
using sailflow.hooks;
using sailflow.result;

namespace sailflow.lanes
{
    /// <summary>阅办：参与者办结自己的沟通待办。</summary>
    public sealed class AcknowledgeLane : AssigneeLaneBase
    {
        /// <summary>
        /// 初始化 AcknowledgeLane 的新实例。
        /// </summary>
        public AcknowledgeLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Acknowledge;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnTaskAcknowledged;

        /// <summary>
        /// 获取或设置 FireTaskLifecycleAfterCore。
        /// </summary>
        protected override bool FireTaskLifecycleAfterCore => false;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => "WF_PROCESS_ACKNOWLEDGE_ERROR";

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out AssigneeLaneContext ctx, WfExecutedResult result)
        {
            ctx = null!;
            if (Context == null || string.IsNullOrWhiteSpace(Context.TaskId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Acknowledge_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.acknowledge.requiresTaskId.warn");
                return false;
            }

            var tm = Sail.ManagerFactory.Tasks;
            var taskView = tm.GetTaskView(Kit, Context.TaskId);
            if (taskView?.ActivityInstanceId == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Acknowledge_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.acknowledge.taskNotFound.warn");
                return false;
            }

            if (!AssigneeRoleHelper.IsAssist(taskView.AssigneeRole)
                && !AssigneeRoleHelper.IsInform(taskView.AssigneeRole))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Acknowledge_NotParticipant;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.acknowledge.requiresAssistOrInform.warn");
                return false;
            }

            var activityInstance = Sail.ManagerFactory.Activities.GetById(Kit, taskView.ActivityInstanceId);
            ctx = new AssigneeLaneContext
            {
                TaskView = taskView,
                ActivityInstance = activityInstance,
                ProcessInstanceId = activityInstance.ProcessInstanceId,
                TaskId = Context.TaskId
            };
            return true;
        }

        /// <summary>
        /// ExecuteCore。
        /// </summary>
        protected override void ExecuteCore(AssigneeLaneContext ctx, WfExecutedResult result)
        {
            var managed = Sail.ManagerFactory.Tasks.Acknowledge(Kit, ctx.TaskId, Context);
            if (managed.Status != WfDataManagedStatusEnum.Success)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = MapException(managed.Message);
                result.Message = managed.Message;
                return;
            }

            result.Status = WfExecutedStatus.Success;
            result.Message = Sail.Messages.GetEngineMessage("taskmanager.acknowledge.success");
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return Sail.Messages.GetEngineMessage("workflowservice.acknowledgeprocess.error", error);
        }

        /// <summary>
        /// ApplyFailedExceptionType。
        /// </summary>
        protected override void ApplyFailedExceptionType(WfExecutedResult result, Exception e)
        {
            result.ExceptionType = WfExceptionType.Acknowledge_RuntimeError;
        }

        static string MapException(string message)
        {
            if (string.IsNullOrEmpty(message))
                return WfExceptionType.Acknowledge_RuntimeError;

            if (ContainsAny(message, "requiresAssistOrInform", "Assist or Inform", "协办或知会",
                    "informNoComment", "cannot submit comments", "不能提交意见"))
                return WfExceptionType.Acknowledge_NotParticipant;

            if (ContainsAny(message, "notMine", "current user's", "只能阅办当前用户"))
                return WfExceptionType.Acknowledge_NotMineTask;

            if (ContainsAny(message, "notTodo", "ready/running", "不在待办状态"))
                return WfExceptionType.Acknowledge_NotInRunning;

            if (ContainsAny(message, "taskNotFound", "task not found", "任务不存在",
                    "requiresTaskId", "requires TaskId", "需要指定待办"))
                return WfExceptionType.Acknowledge_ErrorArguments;

            return WfExceptionType.Acknowledge_RuntimeError;
        }

        static bool ContainsAny(string message, params string[] tokens)
        {
            foreach (var t in tokens)
            {
                if (!string.IsNullOrEmpty(t)
                    && message.Contains(t, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}
