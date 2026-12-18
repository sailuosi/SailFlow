using System;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.log;
using sailflow.result;

namespace sailflow.utils
{
    /// <summary>
    /// 办理信封闸：Task.PI 必须等于 context.PI；实例须 Running；办理动词还要求打开待办。
    /// Start / Reverse 由调用方跳过。
    /// </summary>
    public static class HandleCommandGuard
    {
        public const string ProcessInstanceMismatch = "ProcessInstanceMismatch";
        public const string ProcessInstanceNotRunning = "ProcessInstanceNotRunning";
        public const string TaskNotOpen = "TaskNotOpen";

        public static bool TryMatchProcessInstance(
            SailClient sail,
            FlowCommandContext context,
            string taskProcessInstanceId,
            WfExecutedResult result)
        {
            var envelope = context?.ProcessInstanceId;
            if (string.IsNullOrWhiteSpace(envelope) || string.IsNullOrWhiteSpace(taskProcessInstanceId))
                return true;

            if (string.Equals(envelope.Trim(), taskProcessInstanceId.Trim(), StringComparison.OrdinalIgnoreCase))
                return true;

            Fail(sail, result, ProcessInstanceMismatch,
                "ProcessInstanceId does not match the task process instance.");
            return false;
        }

        public static bool TryRequireRunning(
            SailClient sail,
            SQLBuilder kit,
            string processInstanceId,
            WfExecutedResult result)
        {
            if (sail == null || string.IsNullOrWhiteSpace(processInstanceId))
                return true;

            var pi = kit != null
                ? sail.ProcessInstances.GetById(kit, processInstanceId.Trim())
                : sail.ProcessInstances.GetById(processInstanceId.Trim());
            if (pi != null && pi.ProcessState == (short)ProcessStateEnum.Running)
                return true;

            Fail(sail, result, ProcessInstanceNotRunning,
                "Process instance is not Running.");
            return false;
        }

        public static bool TryRequireOpenTask(
            SailClient sail,
            TaskViewEntity taskView,
            WfExecutedResult result)
        {
            if (taskView != null
                && (taskView.TaskState == (short)TaskStateEnum.Waiting
                    || taskView.TaskState == (short)TaskStateEnum.Reading))
                return true;

            Fail(sail, result, TaskNotOpen, "Task is not open.");
            return false;
        }

        public static bool TryAllowHandle(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            string processInstanceId,
            TaskViewEntity taskView,
            WfExecutedResult result,
            bool requireOpenTask)
        {
            var taskPi = taskView?.ProcessInstanceId ?? processInstanceId;
            if (!TryMatchProcessInstance(sail, context, taskPi, result))
                return false;
            if (!TryRequireRunning(sail, kit, processInstanceId ?? taskPi, result))
                return false;
            if (requireOpenTask && !TryRequireOpenTask(sail, taskView, result))
                return false;
            return true;
        }

        static void Fail(SailClient sail, WfExecutedResult result, string code, string message)
        {
            if (result != null)
            {
                result.Status = WfExecutedStatus.Exception;
                result.ExceptionType = code;
                result.ReasonCode = code;
                result.Message = message;
            }

            if (sail != null)
            {
                SailFailLog.Interrupt(
                    sail,
                    SailLogCategories.Guard,
                    "HandleCommand",
                    "reason={0}",
                    code);
            }
        }
    }
}
