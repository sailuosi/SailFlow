using System;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.log;
using sailflow.result;

namespace sailflow.utils
{
    /// <summary>
    /// Lifecycle 五动词统一硬闸：AdminOps ‖ 发起人 ‖ 当前打开待办本人。
    /// </summary>
    public static class LifecycleAuthGuard
    {
        const string DefaultDenyMessage =
            "Lifecycle requires AdminOps, process starter, or an open task owned by the current user.";

        /// <summary>
        /// Lane 入口：加载 TaskId 对应待办后判定。
        /// </summary>
        public static bool TryAllow(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            ProcessInstanceEntity processInstance,
            string processInstanceId,
            string taskId,
            WfExecutedResult result)
        {
            TaskEntity task = null;
            var resolvedTaskId = !string.IsNullOrWhiteSpace(taskId)
                ? taskId
                : context?.TaskId;
            if (!string.IsNullOrWhiteSpace(resolvedTaskId)
                && sail?.ManagerFactory?.Tasks != null)
                task = sail.ManagerFactory.Tasks.GetTask(kit, resolvedTaskId);

            return TryAllowCore(
                sail,
                context?.UserId,
                context?.AdminOps == true,
                processInstance,
                processInstanceId,
                task,
                result,
                allowCompletedLeaveVeto: context?.LeaveVetoNested == true);
        }

        /// <summary>
        /// 纯判定（可测）：无 PI 时仅 AdminOps；否则 AdminOps / 发起人 / 打开待办属主。
        /// </summary>
        public static bool TryAllowCore(
            SailClient sail,
            string userId,
            bool adminOps,
            ProcessInstanceEntity processInstance,
            string processInstanceId,
            TaskEntity task,
            WfExecutedResult result,
            bool allowCompletedLeaveVeto = false)
        {
            if (adminOps)
                return true;

            if (processInstance == null)
                return Deny(sail, userId, task?.TaskId, result);

            var starterId = processInstance.CreatedUserId;
            if (!string.IsNullOrWhiteSpace(userId)
                && !string.IsNullOrWhiteSpace(starterId)
                && string.Equals(userId, starterId, StringComparison.OrdinalIgnoreCase))
                return true;

            var expectedPi = !string.IsNullOrWhiteSpace(processInstance.ProcessInstanceId)
                ? processInstance.ProcessInstanceId
                : processInstanceId;

            if (task == null)
                return Deny(sail, userId, null, result);

            if (!string.IsNullOrWhiteSpace(expectedPi)
                && !string.Equals(task.ProcessInstanceId, expectedPi, StringComparison.OrdinalIgnoreCase))
                return Deny(sail, userId, task.TaskId, result);

            var open = task.TaskState == (short)TaskStateEnum.Waiting
                || task.TaskState == (short)TaskStateEnum.Reading;
            var nestedCompleted = allowCompletedLeaveVeto
                && task.TaskState == (short)TaskStateEnum.Completed;
            if (!open && !nestedCompleted)
                return Deny(sail, userId, task.TaskId, result);

            if (string.IsNullOrWhiteSpace(userId)
                || !string.Equals(task.SignId, userId, StringComparison.OrdinalIgnoreCase))
                return Deny(sail, userId, task.TaskId, result);

            return true;
        }

        static bool Deny(
            SailClient sail,
            string userId,
            string taskId,
            WfExecutedResult result)
        {
            if (result != null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = WfExceptionType.Lifecycle_NotAuthorized;
                result.Message = sail?.Messages?.GetEngineMessage("lifecycle.auth.notAuthorized.warn")
                    ?? DefaultDenyMessage;
            }

            if (sail != null)
            {
                SailFailLog.Interrupt(
                    sail,
                    SailLogCategories.Guard,
                    "LifecycleAuth",
                    "user={0} task={1} reason={2}",
                    userId ?? "-",
                    taskId ?? "-",
                    WfExceptionType.Lifecycle_NotAuthorized);
            }

            return false;
        }
    }
}
