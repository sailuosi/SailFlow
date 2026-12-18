using System;
using System.Collections.Generic;
using mooSQL.data;
using sailflow.assignee;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.log;
using sailflow.result;

namespace sailflow.utils
{
    /// <summary>
    /// 办理角色硬闸：非主办禁推进/改派席；知会禁写意见；阅办仅协办/知会。
    /// </summary>
    public static class AssigneeRoleGuard
    {
        /// <summary>
        /// RoleCannotAdvance。
        /// </summary>
        public const string RoleCannotAdvance = "RoleCannotAdvance";
        /// <summary>
        /// RoleCannotComment。
        /// </summary>
        public const string RoleCannotComment = "RoleCannotComment";
        /// <summary>
        /// RoleAcknowledgeDenied。
        /// </summary>
        public const string RoleAcknowledgeDenied = "RoleAcknowledgeDenied";

        static readonly HashSet<FlowOperation> AdvanceOperations = new()
        {
            FlowOperation.Run,
            FlowOperation.Reject,
            FlowOperation.SendBack,
            FlowOperation.SignForward,
            FlowOperation.Transfer,
            FlowOperation.Delegate,
            FlowOperation.ChangeAssignee,
            FlowOperation.RemoveAssignee,
            FlowOperation.TakeOn,
            FlowOperation.AddAssignee,
            FlowOperation.AddAssist,
            FlowOperation.AddInform,
            FlowOperation.Consult,
            FlowOperation.Revise,
            FlowOperation.Resend,
            FlowOperation.Jump,
            FlowOperation.Close,
            FlowOperation.Withdraw,
        };

        /// <summary>
        /// TryAllow。
        /// </summary>
        public static bool TryAllow(
            SailClient sail,
            SQLBuilder kit,
            string taskId,
            FlowOperation operation,
            WfExecutedResult result,
            FlowCommandContext context = null)
        {
            if (string.IsNullOrWhiteSpace(taskId) || sail == null || kit == null)
                return true;

            var task = sail.ManagerFactory.Tasks.GetTask(kit, taskId);
            if (task == null)
                return true;

            var role = task.AssigneeRole;

            if (operation == FlowOperation.Acknowledge)
            {
                if (AssigneeRoleHelper.IsAssist(role) || AssigneeRoleHelper.IsInform(role))
                {
                    if (AssigneeRoleHelper.IsInform(role) && HasComment(context))
                    {
                        Fail(sail, result, RoleCannotComment, operation, taskId,
                            "Inform role cannot submit comments.");
                        return false;
                    }
                    return true;
                }

                Fail(sail, result, RoleAcknowledgeDenied, operation, taskId,
                    "Acknowledge requires Assist or Inform task.");
                return false;
            }

            if (AdvanceOperations.Contains(operation) && !AssigneeRoleHelper.CanAdvance(role))
            {
                Fail(sail, result, RoleCannotAdvance, operation, taskId,
                    "Only Host assignee can perform " + operation + ".");
                return false;
            }

            if (AssigneeRoleHelper.IsInform(role) && HasComment(context))
            {
                Fail(sail, result, RoleCannotComment, operation, taskId,
                    "Inform role cannot submit comments.");
                return false;
            }

            return true;
        }

        /// <summary>与写路径同一套意见键（含 DynamicVariables sail.comment）。</summary>
        public static bool HasComment(FlowCommandContext context)
            => TrackComment.HasAny(context);

        static void Fail(
            SailClient sail,
            WfExecutedResult result,
            string reason,
            FlowOperation operation,
            string taskId,
            string message)
        {
            result.Status = WfExecutedStatus.Failed;
            result.ReasonCode = reason;
            result.Message = message;
            SailFailLog.Interrupt(
                sail,
                SailLogCategories.Guard,
                "AssigneeRole",
                "op={0} task={1} reason={2} msg={3}",
                operation,
                taskId,
                reason,
                message);
        }
    }
}
