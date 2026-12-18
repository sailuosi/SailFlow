using System;
using System.Collections.Generic;
using mooSQL.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.data;
using sailflow.run;
using sailflow.xml;
using sailflow.hub.Resource;

namespace sailflow.run{
    /// <summary>
    /// 子流程结束后续推主流程时的下一跳办理人预填与完成态校验（四处 End / SubProcess 中介共用）。
    /// </summary>
    internal static class SubProcessMainContinueHelper
    {
        /// <summary>同步续推时写入 context.DynamicVariables，供主流程 SubProcess 中介确定性校验。</summary>
        internal const string DynCompletedSubProcessInstanceId = "sail.completedSubProcessInstanceId";

        /// <summary>
        /// 按主流程被调子活动出口预填 <see cref="FlowCommandContext.NextActivityPerformers"/>。
        /// Roles 有值时按角色展开；为空且非 End 时回落为办结人（对齐宿主首跳 selectModel=Pick 默认填人）。
        /// </summary>
        /// <param name="sail">流程运行根实例。</param>
        /// <param name="mainActivityInstanceId">主流程被调子活动的节点实例 Id。</param>
        /// <param name="mainActivityId">主流程被调子活动的活动定义 Id。</param>
        /// <param name="kit">共用事务 SQL 构建器。</param>
        /// <param name="completedSubProcessInstanceId">刚 Complete 的子流程实例 Id；写入 DynamicVariables 供续推校验。</param>
        internal static FlowCommandContext FillNextActivityPerformers(
            SailClient sail,
            string mainActivityInstanceId,
            string mainActivityId,
            SQLBuilder kit,
            string completedSubProcessInstanceId = null)
        {
            var pm = sail.ProcessInstances;
            var mainProcessInstance = pm.GetByActivity(kit, mainActivityInstanceId);
            var processModel = sail.ProcessModelFactory.CreateByProcessInstance(kit, mainProcessInstance);

            var task = sail.ManagerFactory.Tasks.GetTaskByActivity(
                kit, mainProcessInstance.ProcessInstanceId, mainActivityInstanceId);
            if (task == null || string.IsNullOrWhiteSpace(task.TaskId))
            {
                throw new WfRuntimeException(
                    "Main subprocess shell task missing for ActivityInstanceId="
                    + mainActivityInstanceId);
            }

            var context = new FlowCommandContext
            {
                BizChannel = mainProcessInstance.BizChannel,
                BizPK = mainProcessInstance.BizPK,
                BizCode = mainProcessInstance.BizCode,
                ProcessId = mainProcessInstance.ProcessId,
                ProcessInstanceId = mainProcessInstance.ProcessInstanceId,
                Version = mainProcessInstance.Version,
                UserId = task.SignId,
                UserName = task.SignName,
                TaskId = task.TaskId,
                ActivityInstanceId = mainActivityInstanceId,
                Conditions = new Dictionary<string, string>()
            };

            var taskView = sail.ManagerFactory.Tasks.GetTaskView(kit, task.TaskId);
            context.Conditions = sail.ManagerFactory.ProcessVariables.GetVariableByTask(
                kit,
                taskView ?? new TaskViewEntity
                {
                    TaskId = task.TaskId,
                    ProcessInstanceId = mainProcessInstance.ProcessInstanceId,
                    ActivityInstanceId = mainActivityInstanceId
                },
                context.Conditions)
                ?? context.Conditions;

            var nextSteps = processModel.GetNextActivityListView(
                mainActivityId,
                mainActivityInstanceId,
                context.Conditions,
                kit,
                context).StepList;

            if (!string.IsNullOrWhiteSpace(completedSubProcessInstanceId))
            {
                context.DynamicVariables ??= new Dictionary<string, string>();
                context.DynamicVariables[DynCompletedSubProcessInstanceId] = completedSubProcessInstanceId.Trim();
            }

            var dict = new Dictionary<string, PerformerList>();
            foreach (var node in nextSteps ?? Array.Empty<NodeView>())
            {
                var roles = node.Roles ?? new List<Role>();
                var performerList = PerformerBuilder.CreatePerformerList(roles);
                if (node.ActivityType != ActivityTypeEnum.EndNode
                    && performerList.Count == 0
                    && !string.IsNullOrWhiteSpace(context.UserId))
                {
                    performerList = PerformerBuilder.CreatePerformerList(
                        context.UserId,
                        string.IsNullOrWhiteSpace(context.UserName) ? context.UserId : context.UserName);
                }

                dict[node.ActivityId] = performerList;
            }

            context.NextActivityPerformers = dict;
            return context;
        }

        /// <summary>
        /// 主流程 SubProcess 节点推进前：优先用同步续推写入的子 PI Id 校验；否则回落库查。
        /// </summary>
        internal static bool IsInvokedSubProcessCompleted(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            ActivityInstanceEntity fromActivityInstance)
        {
            if (fromActivityInstance == null
                || string.IsNullOrWhiteSpace(fromActivityInstance.ActivityInstanceId))
                return false;

            var pim = sail.ProcessInstances;
            if (context?.DynamicVariables != null
                && context.DynamicVariables.TryGetValue(DynCompletedSubProcessInstanceId, out var completedId)
                && !string.IsNullOrWhiteSpace(completedId))
            {
                var child = pim.GetById(kit, completedId.Trim());
                if (child == null)
                    return false;
                if (child.ProcessState != (short)ProcessStateEnum.Completed)
                    return false;
                if (!string.Equals(
                        child.InvokedActInstanceId,
                        fromActivityInstance.ActivityInstanceId,
                        StringComparison.OrdinalIgnoreCase))
                    return false;
                if (!string.IsNullOrWhiteSpace(child.InvokedActivityId)
                    && !string.IsNullOrWhiteSpace(fromActivityInstance.ActivityId)
                    && !string.Equals(
                        child.InvokedActivityId,
                        fromActivityInstance.ActivityId,
                        StringComparison.OrdinalIgnoreCase))
                    return false;
                return true;
            }

            return pim.CheckSubProcessInstanceCompleted(
                kit,
                fromActivityInstance.ActivityInstanceId,
                fromActivityInstance.ActivityId);
        }
    }
}
