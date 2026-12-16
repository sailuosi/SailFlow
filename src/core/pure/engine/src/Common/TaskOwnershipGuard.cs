using System;
using sailflow.data;
using sailflow.hosting;
using sailflow.log;
using sailflow.result;

namespace sailflow.utils
{
    /// <summary>
    /// 办理归属双轨：AdminOps ‖ IsMine ‖（可选）发起人。
    /// 对齐 Transfer 的 AdminOps 豁免，供 Jump/Reject/Close 与既有 IsMine 路径复用。
    /// </summary>
    public static class TaskOwnershipGuard
    {
        /// <summary>
        /// 若允许则返回 true；否则写入 result 并返回 false。
        /// </summary>
        public static bool TryAllowMineOrAdmin(
            SailClient sail,
            TaskViewEntity taskView,
            string userId,
            bool adminOps,
            WfExecutedResult result,
            string exceptionType,
            string message,
            bool allowStarter = false,
            string starterUserId = null)
        {
            if (adminOps)
                return true;

            // 与 Transfer 一致：忽略大小写比对 SignId（不依赖 Tasks.IsMine 的 ==）
            if (taskView != null
                && !string.IsNullOrWhiteSpace(userId)
                && string.Equals(taskView.SignId, userId, StringComparison.OrdinalIgnoreCase))
                return true;

            if (allowStarter
                && !string.IsNullOrWhiteSpace(starterUserId)
                && !string.IsNullOrWhiteSpace(userId)
                && string.Equals(userId, starterUserId, StringComparison.OrdinalIgnoreCase))
                return true;

            if (result != null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = exceptionType;
                result.Message = message;
            }

            if (sail != null)
            {
                SailFailLog.Interrupt(
                    sail,
                    SailLogCategories.Guard,
                    "TaskOwnership",
                    "user={0} task={1} adminOps={2} reason={3}",
                    userId ?? "-",
                    taskView?.TaskId ?? "-",
                    adminOps,
                    exceptionType ?? "-");
            }

            return false;
        }
    }
}
