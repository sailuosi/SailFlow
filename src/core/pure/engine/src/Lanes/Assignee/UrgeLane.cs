using System;
using System.Collections.Generic;
using mooSQL.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.events;
using sailflow.hooks;
using sailflow.result;

namespace sailflow.lanes
{
    /// <summary>
    /// 催办：对当前节点未办待办发 <see cref="TaskNotifyKind.Urged"/>，不改状态、不推进。
    /// <c>TaskId</c> 定位活动；可选 <c>NextActivityPerformers</c> 限定催办对象（空=全部打开待办）。
    /// </summary>
    public sealed class UrgeLane : AssigneeLaneBase
    {
        HashSet<string> _filterUserIds;

        /// <summary>
        /// 初始化 UrgeLane 的新实例。
        /// </summary>
        public UrgeLane(SailClient sail, SQLBuilder kit, FlowCommandContext context)
            : base(sail, kit, context)
        {
        }

        /// <summary>
        /// 获取或设置 Operation。
        /// </summary>
        public override FlowOperation Operation => FlowOperation.Urge;

        /// <summary>
        /// 获取或设置 SuccessEvent。
        /// </summary>
        protected override EventFireTypeEnum SuccessEvent => EventFireTypeEnum.OnProcessUrged;

        /// <summary>Manager 内已逐条 Urged Notifier。</summary>
        protected override bool FireTaskLifecycleAfterCore => false;

        /// <summary>
        /// 获取或设置 ErrorLogName。
        /// </summary>
        protected override string ErrorLogName => "WF_PROCESS_URGE_ERROR";

        /// <summary>
        /// TryLoadContext。
        /// </summary>
        protected override bool TryLoadContext(out AssigneeLaneContext ctx, WfExecutedResult result)
        {
            ctx = null!;
            if (Context == null || string.IsNullOrWhiteSpace(Context.TaskId))
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Urge_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.urge.requiresTaskId.warn");
                return false;
            }

            var targets = TransferLane.FlattenTransferTargets(Context);
            _filterUserIds = null;
            if (targets.Count > 0)
            {
                _filterUserIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var p in targets)
                {
                    if (!string.IsNullOrWhiteSpace(p?.UserId))
                        _filterUserIds.Add(p.UserId);
                }
            }

            var tm = Sail.ManagerFactory.Tasks;
            var taskView = tm.GetTaskView(Kit, Context.TaskId);
            if (taskView?.ActivityInstanceId == null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Urge_ErrorArguments;
                result.Message = Sail.Messages.GetEngineMessage("taskmanager.urge.taskNotFound.warn");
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
            var managed = Sail.ManagerFactory.Tasks.UrgeOpenTasks(Kit, ctx.TaskId, Context, _filterUserIds);
            if (managed.Status != WfDataManagedStatusEnum.Success)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = MapException(managed.Message);
                result.Message = managed.Message;
                return;
            }

            result.Status = WfExecutedStatus.Success;
            result.Message = Sail.Messages.GetEngineMessage("taskmanager.urge.success");
        }

        /// <summary>
        /// FormatFailedMessage。
        /// </summary>
        protected override string FormatFailedMessage(Exception e)
        {
            var error = e.InnerException != null ? e.InnerException.Message : e.Message;
            return Sail.Messages.GetEngineMessage("workflowservice.urgeprocess.error", error);
        }

        /// <summary>
        /// ApplyFailedExceptionType。
        /// </summary>
        protected override void ApplyFailedExceptionType(WfExecutedResult result, Exception e)
        {
            result.ExceptionType = WfExceptionType.Urge_RuntimeError;
        }

        static string MapException(string message)
        {
            if (string.IsNullOrEmpty(message))
                return WfExceptionType.Urge_RuntimeError;

            if (ContainsAny(message, "noOpenTasks", "no open task", "没有可通知"))
                return WfExceptionType.Urge_NoOpenTasks;

            if (ContainsAny(message, "activityNotRunning", "ready/running", "不在就绪或运行"))
                return WfExceptionType.Urge_NotInRunning;

            if (ContainsAny(message, "taskNotFound", "task not found", "任务不存在",
                    "requiresTaskId", "requires TaskId", "需要指定待办"))
                return WfExceptionType.Urge_ErrorArguments;

            return WfExceptionType.Urge_RuntimeError;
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
