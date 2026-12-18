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
    /// 知会：向当前扁节点追加知会席待办（role=2，无意见、不锁主办），不推进下一节点。
    /// 目标人取自 <c>NextActivityPerformers</c>（增量）；定位活动靠 <c>TaskId</c>。
    /// </summary>
    public sealed class AddInformLane : AssigneeLaneBase
    {
        PerformerList _targets;

        /// <summary>
        /// 初始化 AddInformLane 的新实例。
        /// </summary>
        public AddInformLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.AddInform;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnInformAdded;

        /// <summary><see cref="sailflow.data.ITaskManager.AddInforms"/> 内已 FireTaskLifecycle(Created)。</summary>
        protected override bool FireTaskLifecycleAfterCore => false;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => "WF_PROCESS_ADD_INFORM_ERROR";

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out AssigneeLaneContext ctx, WfExecutedResult result)
        {
            ctx = null!;
            if (Context == null || string.IsNullOrWhiteSpace(Context.TaskId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.AddInform_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.addinform.requiresTaskId.warn");
                return false;
            }

            _targets = TransferLane.FlattenTransferTargets(Context);
            if (_targets.Count == 0)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.AddInform_NoneTargets;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.addinform.noneTargets.warn");
                return false;
            }

            var tm = Sail.ManagerFactory.Tasks;
            var taskView = tm.GetTaskView(Kit, Context.TaskId);
            if (taskView?.ActivityInstanceId == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.AddInform_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.addinform.taskNotFound.warn");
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
            var managed = Sail.ManagerFactory.Tasks.AddInforms(Kit, ctx.TaskId, Context, _targets);
            if (managed.Status != WfDataManagedStatusEnum.Success)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = MapException(managed.Message);
                result.Message = managed.Message;
                return;
            }

            result.Status = WfExecutedStatus.Success;
            result.Message = Sail.Messages.GetEngineMessage("taskmanager.addinform.success");
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return Sail.Messages.GetEngineMessage("workflowservice.addinformprocess.error", error);
        }

        /// <summary>
        /// ApplyFailedExceptionType。
        /// </summary>
        protected override void ApplyFailedExceptionType(WfExecutedResult result, Exception e)
        {
            result.ExceptionType = WfExceptionType.AddInform_RuntimeError;
        }

        static string MapException(string message)
        {
            if (string.IsNullOrEmpty(message))
                return WfExceptionType.AddInform_RuntimeError;

            if (ContainsAny(message, "notFlat", "flat", "SignTogether", "SignForward", "扁节点", "会签", "加签"))
                return WfExceptionType.AddInform_NotFlatNode;

            if (ContainsAny(message, "alreadyOpen", "already open", "均已是打开"))
                return WfExceptionType.AddInform_AlreadyAssignee;

            if (ContainsAny(message, "activityNotRunning", "ready/running", "不在就绪或运行"))
                return WfExceptionType.AddInform_NotInRunning;

            if (ContainsAny(message, "taskNotFound", "task not found", "任务不存在",
                    "requiresTaskId", "requires TaskId", "需要指定待办"))
                return WfExceptionType.AddInform_ErrorArguments;

            if (ContainsAny(message, "noneTargets", "at least one target", "至少需要一个"))
                return WfExceptionType.AddInform_NoneTargets;

            return WfExceptionType.AddInform_RuntimeError;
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
