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
    /// 沟通：为选中人建参与者待办（role=1），锁定发起人审批直至全员阅办或收回。
    /// </summary>
    public sealed class ConsultLane : AssigneeLaneBase
    {
        PerformerList _targets;

        /// <summary>
        /// 初始化 ConsultLane 的新实例。
        /// </summary>
        public ConsultLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Consult;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessConsulted;

        /// <summary>
        /// 获取或设置 FireTaskLifecycleAfterCore。
        /// </summary>
        protected override bool FireTaskLifecycleAfterCore => false;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => "WF_PROCESS_CONSULT_ERROR";

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out AssigneeLaneContext ctx, WfExecutedResult result)
        {
            ctx = null!;
            if (Context == null || string.IsNullOrWhiteSpace(Context.TaskId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Consult_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.consult.requiresTaskId.warn");
                return false;
            }

            _targets = TransferLane.FlattenTransferTargets(Context);
            if (_targets.Count == 0)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Consult_NoneTargets;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.consult.noneTargets.warn");
                return false;
            }

            var tm = Sail.ManagerFactory.Tasks;
            var taskView = tm.GetTaskView(Kit, Context.TaskId);
            if (taskView?.ActivityInstanceId == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Consult_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.consult.taskNotFound.warn");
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
            var managed = Sail.ManagerFactory.Tasks.Consult(Kit, ctx.TaskId, Context, _targets);
            if (managed.Status != WfDataManagedStatusEnum.Success)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = MapException(managed.Message);
                result.Message = managed.Message;
                return;
            }

            result.Status = WfExecutedStatus.Success;
            result.Message = Sail.Messages.GetEngineMessage("taskmanager.consult.success");
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return Sail.Messages.GetEngineMessage("workflowservice.consultprocess.error", error);
        }

        /// <summary>
        /// ApplyFailedExceptionType。
        /// </summary>
        protected override void ApplyFailedExceptionType(WfExecutedResult result, Exception e)
        {
            result.ExceptionType = WfExceptionType.Consult_RuntimeError;
        }

        static string MapException(string message)
        {
            if (string.IsNullOrEmpty(message))
                return WfExceptionType.Consult_RuntimeError;

            if (ContainsAny(message, "notMine", "current user's", "只能从当前用户"))
                return WfExceptionType.Consult_NotMineTask;

            if (ContainsAny(message, "activityNotRunning", "notTodo", "ready/running",
                    "不在就绪或运行", "不在待办状态"))
                return WfExceptionType.Consult_NotInRunning;

            if (ContainsAny(message, "noneTargets", "noParticipant", "fromParticipant",
                    "at least one target", "participant", "至少需要一个", "未创建有效", "参与者待办发起"))
                return WfExceptionType.Consult_NoneTargets;

            if (ContainsAny(message, "taskNotFound", "task not found", "源任务不存在",
                    "requiresTaskId", "requires TaskId", "需要指定待办"))
                return WfExceptionType.Consult_ErrorArguments;

            return WfExceptionType.Consult_RuntimeError;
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
