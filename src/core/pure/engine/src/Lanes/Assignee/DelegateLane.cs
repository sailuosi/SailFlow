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
    /// 委派：本人待办交给一人代办（挂 EntrustedTaskId）；受托人办结后自动回转原人，不推进节点。
    /// 目标取自 <c>NextActivityPerformers</c>（取首个有效用户）；≠ <see cref="TransferLane"/>。
    /// </summary>
    public sealed class DelegateLane : AssigneeLaneBase
    {
        PerformerList _targets;

        /// <summary>
        /// 初始化 DelegateLane 的新实例。
        /// </summary>
        public DelegateLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// Operation 委托。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Delegate;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessDelegated;

        /// <summary>
        /// 获取或设置 FireTaskLifecycleAfterCore。
        /// </summary>
        protected override bool FireTaskLifecycleAfterCore => false;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => "WF_PROCESS_DELEGATE_ERROR";

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out AssigneeLaneContext ctx, WfExecutedResult result)
        {
            ctx = null!;
            if (Context == null || string.IsNullOrWhiteSpace(Context.TaskId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Delegate_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.delegate.requiresTaskId.warn");
                return false;
            }

            _targets = TransferLane.FlattenTransferTargets(Context);
            if (_targets.Count == 0)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Delegate_NoneTargets;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.delegate.noneTargets.warn");
                return false;
            }

            var tm = Sail.ManagerFactory.Tasks;
            var taskView = tm.GetTaskView(Kit, Context.TaskId);
            if (taskView?.ActivityInstanceId == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Delegate_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.delegate.taskNotFound.warn");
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
            var managed = Sail.ManagerFactory.Tasks.Delegate(Kit, ctx.TaskId, Context, _targets);
            if (managed.Status != WfDataManagedStatusEnum.Success)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = MapException(managed.Message);
                result.Message = managed.Message;
                return;
            }

            result.Status = WfExecutedStatus.Success;
            result.Message = Sail.Messages.GetEngineMessage("taskmanager.delegate.success");
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return Sail.Messages.GetEngineMessage("workflowservice.delegateprocess.error", error);
        }

        /// <summary>
        /// ApplyFailedExceptionType。
        /// </summary>
        protected override void ApplyFailedExceptionType(WfExecutedResult result, Exception e)
        {
            result.ExceptionType = WfExceptionType.Delegate_RuntimeError;
        }

        static string MapException(string message)
        {
            if (string.IsNullOrEmpty(message))
                return WfExceptionType.Delegate_RuntimeError;

            if (ContainsAny(message, "cannotNest", "already a delegated", "不可嵌套", "已是委派"))
                return WfExceptionType.Delegate_Nested;

            if (ContainsAny(message, "targetHasOpen", "already has an open task", "已有打开待办"))
                return WfExceptionType.Delegate_NoneTargets;

            if (ContainsAny(message, "toSelf", "Cannot delegate to self", "不能委派给自己",
                    "notMine", "current user's", "只能委派当前用户"))
                return WfExceptionType.Delegate_NotMineTask;

            if (ContainsAny(message, "activityNotRunning", "notTodo", "ready/running", "to-do",
                    "不在就绪或运行", "不在待办状态"))
                return WfExceptionType.Delegate_NotInRunning;

            if (ContainsAny(message, "taskNotFound", "task not found", "任务不存在",
                    "requiresTaskId", "requires TaskId", "需要指定待办"))
                return WfExceptionType.Delegate_ErrorArguments;

            if (ContainsAny(message, "noneTargets", "at least one target", "至少需要一个"))
                return WfExceptionType.Delegate_NoneTargets;

            return WfExceptionType.Delegate_RuntimeError;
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
