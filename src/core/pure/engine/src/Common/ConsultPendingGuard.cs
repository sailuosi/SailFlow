using System;
using System.Collections.Generic;
using mooSQL.data;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.log;
using sailflow.result;

namespace sailflow.utils
{
    /// <summary>
    /// 沟通等待协议硬锁：源审批 Task 下仍有打开参与者时，禁止推进/改责任类动词。
    /// VoteSubmit / Approve 宿主按钮均映射 <see cref="FlowOperation.Run"/>，直调 RunProcess 亦受本 Guard。
    /// </summary>
    public static class ConsultPendingGuard
    {
        static readonly HashSet<FlowOperation> LockedOperations = new()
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
            FlowOperation.Revise,
            FlowOperation.Resend,
            FlowOperation.Jump,
            FlowOperation.Close,
        };

        /// <summary>
        /// 办理条按钮 id → 引擎操作。Approve / VoteSubmit 均 ≡ <see cref="FlowOperation.Run"/>。
        /// 未列出的按钮（Consult / Acknowledge / RecallConsult / Urge / Copyto 等）不锁。
        /// </summary>
        static readonly Dictionary<string, FlowOperation> WorkbenchButtonOperations =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["Approve"] = FlowOperation.Run,
                ["VoteSubmit"] = FlowOperation.Run,
                ["Reject"] = FlowOperation.Reject,
                ["SendBack"] = FlowOperation.SendBack,
                ["SignForward"] = FlowOperation.SignForward,
                ["Transfer"] = FlowOperation.Transfer,
                ["Delegate"] = FlowOperation.Delegate,
                ["ChangeAssignee"] = FlowOperation.ChangeAssignee,
                ["RemoveAssignee"] = FlowOperation.RemoveAssignee,
                ["TakeOn"] = FlowOperation.TakeOn,
                ["AddAssignee"] = FlowOperation.AddAssignee,
                ["AddAssist"] = FlowOperation.AddAssist,
                ["AddInform"] = FlowOperation.AddInform,
                ["Revise"] = FlowOperation.Revise,
                ["Resend"] = FlowOperation.Resend,
                ["Jump"] = FlowOperation.Jump,
                ["Close"] = FlowOperation.Close,
            };

        /// <summary>引擎操作是否在沟通硬锁集内（含 Run；VoteSubmit 宿主入口应走 RunProcess）。</summary>
        public static bool IsOperationLocked(FlowOperation operation) =>
            LockedOperations.Contains(operation);

        /// <summary>
        /// Workbench 办理条按钮在 ConsultPending 时是否应禁用。
        /// VoteSubmit≡Approve≡Run；不含 Urge / Consult / Acknowledge / RecallConsult。
        /// </summary>
        public static bool IsWorkbenchButtonLocked(string? buttonId)
        {
            if (string.IsNullOrWhiteSpace(buttonId))
                return false;
            return WorkbenchButtonOperations.TryGetValue(buttonId.Trim(), out var op)
                   && LockedOperations.Contains(op);
        }

        /// <summary>
        /// 若应拦截则写入 <paramref name="result"/> 并返回 false；否则返回 true 继续。
        /// </summary>
        public static bool TryAllow(
            SailClient sail,
            SQLBuilder kit,
            string taskId,
            FlowOperation operation,
            WfExecutedResult result)
        {
            if (!LockedOperations.Contains(operation))
                return true;
            if (string.IsNullOrWhiteSpace(taskId) || sail == null || kit == null)
                return true;

            if (!sail.ManagerFactory.Tasks.HasOpenParticipants(kit, taskId))
                return true;

            result.Status = WfExecutedStatus.Failed;
            result.ReasonCode = WfExceptionType.ConsultPending;
            result.Message = "Consult pending: wait for participants to acknowledge or recall consult.";
            SailFailLog.Interrupt(
                sail,
                SailLogCategories.Guard,
                "ConsultPending",
                "op={0} task={1} msg={2}",
                operation,
                taskId,
                result.Message);
            return false;
        }
    }
}
