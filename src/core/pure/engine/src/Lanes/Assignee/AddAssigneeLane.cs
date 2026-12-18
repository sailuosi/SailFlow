using System;
using mooSQL.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.events;
using sailflow.hooks;
using sailflow.result;

namespace sailflow.lanes
{
    /// <summary>
    /// 加人：向当前扁节点追加普通办理人待办，不推进下一节点、不压加签栈。
    /// 目标人取自 <c>NextActivityPerformers</c>（增量）；定位活动靠 <c>TaskId</c>。
    /// </summary>
    public sealed class AddAssigneeLane : AssigneeLaneBase
    {
        PerformerList _targets;

        /// <summary>
        /// 初始化 AddAssigneeLane 的新实例。
        /// </summary>
        public AddAssigneeLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.AddAssignee;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnAssigneeAdded;

        /// <summary><see cref="sailflow.data.ITaskManager.AddAssignees"/> 内已 FireTaskLifecycle(Created)。</summary>
        protected override bool FireTaskLifecycleAfterCore => false;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => "WF_PROCESS_ADD_ASSIGNEE_ERROR";

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out AssigneeLaneContext ctx, WfExecutedResult result)
        {
            ctx = null!;
            if (Context == null || string.IsNullOrWhiteSpace(Context.TaskId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.AddAssignee_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.addassignee.requiresTaskId.warn");
                return false;
            }

            _targets = TransferLane.FlattenTransferTargets(Context);
            if (_targets.Count == 0)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.AddAssignee_NoneTargets;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.addassignee.noneTargets.warn");
                return false;
            }

            var tm = Sail.ManagerFactory.Tasks;
            var taskView = tm.GetTaskView(Kit, Context.TaskId);
            if (taskView?.ActivityInstanceId == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.AddAssignee_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.addassignee.taskNotFound.warn");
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
            var managed = Sail.ManagerFactory.Tasks.AddAssignees(Kit, ctx.TaskId, Context, _targets);
            if (managed.Status != WfDataManagedStatusEnum.Success)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = MapException(managed.Message);
                result.Message = managed.Message;
                return;
            }

            result.Status = WfExecutedStatus.Success;
            result.Message = Sail.Messages.GetEngineMessage("taskmanager.addassignee.success");
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return Sail.Messages.GetEngineMessage("workflowservice.addassigneeprocess.error", error);
        }

        /// <summary>
        /// ApplyFailedExceptionType。
        /// </summary>
        protected override void ApplyFailedExceptionType(WfExecutedResult result, Exception e)
        {
            result.ExceptionType = WfExceptionType.AddAssignee_RuntimeError;
        }

        static string MapException(string message)
        {
            if (string.IsNullOrEmpty(message))
                return WfExceptionType.AddAssignee_RuntimeError;

            if (ContainsAny(message, "notFlat", "flat", "SignTogether", "SignForward", "扁节点", "会签", "加签"))
                return WfExceptionType.AddAssignee_NotFlatNode;

            if (ContainsAny(message, "alreadyOpen", "already open", "均已是打开"))
                return WfExceptionType.AddAssignee_AlreadyAssignee;

            if (ContainsAny(message, "activityNotRunning", "ready/running", "不在就绪或运行"))
                return WfExceptionType.AddAssignee_NotInRunning;

            if (ContainsAny(message, "taskNotFound", "task not found", "任务不存在",
                    "requiresTaskId", "requires TaskId", "需要指定待办"))
                return WfExceptionType.AddAssignee_ErrorArguments;

            if (ContainsAny(message, "noneTargets", "at least one target", "至少需要一个"))
                return WfExceptionType.AddAssignee_NoneTargets;

            return WfExceptionType.AddAssignee_RuntimeError;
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
