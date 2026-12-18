using System;
using mooSQL.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.events;
using sailflow.hooks;
using sailflow.result;
using sailflow.data;

namespace sailflow.lanes
{
    /// <summary>
    /// 认领/承办：或签（Race/GroupRace）下独占待办，旁关他人（或同组），不推进下一节点。
    /// </summary>
    public sealed class TakeOnLane : AssigneeLaneBase
    {
        /// <summary>
        /// 初始化 TakeOnLane 的新实例。
        /// </summary>
        public TakeOnLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.TakeOn;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnAssigneeTakeOn;

        /// <summary><see cref="sailflow.data.ITaskManager.TakeOnExclusive"/> 内已 FireTaskLifecycle(Cancelled)。</summary>
        protected override bool FireTaskLifecycleAfterCore => false;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => "WF_PROCESS_TAKEON_ERROR";

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out AssigneeLaneContext ctx, WfExecutedResult result)
        {
            ctx = null!;
            if (Context == null || string.IsNullOrWhiteSpace(Context.TaskId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.TakeOn_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.takeon.requiresTaskId.warn");
                return false;
            }

            var tm = Sail.ManagerFactory.Tasks;
            var taskView = tm.GetTaskView(Kit, Context.TaskId);
            if (taskView?.ActivityInstanceId == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.TakeOn_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.takeon.taskNotFound.warn");
                return false;
            }

            if (!AssigneeRoleHelper.CanAdvance(taskView.AssigneeRole))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.TakeOn_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.takeon.requiresHost.warn");
                return false;
            }

            if (!string.IsNullOrWhiteSpace(Context.UserId)
                && !string.Equals(taskView.SignId, Context.UserId, StringComparison.OrdinalIgnoreCase))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.TakeOn_NotMineTask;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.takeon.notMine.warn");
                return false;
            }

            var activityInstance = Sail.ManagerFactory.Activities.GetById(Kit, taskView.ActivityInstanceId);
            if (activityInstance == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.TakeOn_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.takeon.activityNotFound.warn");
                return false;
            }

            if (activityInstance.ActivityState != (short)ActivityStateEnum.Ready
                && activityInstance.ActivityState != (short)ActivityStateEnum.Running)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.TakeOn_NotInRunning;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.takeon.activityNotRunning.warn");
                return false;
            }

            var leaveType = ResolveLeaveType(activityInstance);
            if (!TakeOnPeerHelper.IsTakeOnLeaveAllowed(leaveType))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.TakeOn_LeaveNotAllowed;
                result.ReasonCode = WfExceptionType.TakeOnLeaveNotAllowed;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.takeon.leaveNotAllowed.warn");
                return false;
            }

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
            var managed = Sail.ManagerFactory.Tasks.TakeOnExclusive(Kit, ctx.TaskId, Context);
            if (managed.Status != WfDataManagedStatusEnum.Success)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = MapException(managed.Message);
                result.Message = managed.Message;
                if (string.Equals(result.ExceptionType, WfExceptionType.TakeOn_LeaveNotAllowed, StringComparison.Ordinal))
                    result.ReasonCode = WfExceptionType.TakeOnLeaveNotAllowed;
                return;
            }

            result.Status = WfExecutedStatus.Success;
            result.Message = Sail.Messages.GetEngineMessage("taskmanager.takeon.success");
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return Sail.Messages.GetEngineMessage("workflowservice.takeonprocess.error", error);
        }

        /// <summary>
        /// ApplyFailedExceptionType。
        /// </summary>
        protected override void ApplyFailedExceptionType(WfExecutedResult result, Exception e)
        {
            result.ExceptionType = WfExceptionType.TakeOn_RuntimeError;
        }

        string ResolveLeaveType(ActivityInstanceEntity activityInstance)
        {
            if (!string.IsNullOrWhiteSpace(activityInstance.LeaveJudgeType))
                return activityInstance.LeaveJudgeType;

            if (!string.IsNullOrWhiteSpace(activityInstance.MainActInstanceId)
                && !string.Equals(
                    activityInstance.MainActInstanceId,
                    activityInstance.ActivityInstanceId,
                    StringComparison.OrdinalIgnoreCase))
            {
                var main = Sail.ManagerFactory.Activities.GetById(Kit, activityInstance.MainActInstanceId);
                if (!string.IsNullOrWhiteSpace(main?.LeaveJudgeType))
                    return main.LeaveJudgeType;
            }

            return activityInstance.LeaveJudgeType;
        }

        static string MapException(string message)
        {
            if (string.IsNullOrEmpty(message))
                return WfExceptionType.TakeOn_RuntimeError;

            if (ContainsAny(message, "leaveNotAllowed", "Leave=Race", "GroupRace", "仅支持 Leave"))
                return WfExceptionType.TakeOn_LeaveNotAllowed;

            if (ContainsAny(message, "activityNotRunning", "notTodo", "ready/running",
                    "不在就绪或运行", "不在待办状态"))
                return WfExceptionType.TakeOn_NotInRunning;

            if (ContainsAny(message, "notMine", "current user's", "只能认领当前用户"))
                return WfExceptionType.TakeOn_NotMineTask;

            if (ContainsAny(message, "requiresHost", "Host assignee", "主办待办",
                    "taskNotFound", "activityNotFound", "requiresTaskId", "requires TaskId",
                    "任务不存在", "活动不存在", "需要指定待办"))
                return WfExceptionType.TakeOn_ErrorArguments;

            return WfExceptionType.TakeOn_RuntimeError;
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
