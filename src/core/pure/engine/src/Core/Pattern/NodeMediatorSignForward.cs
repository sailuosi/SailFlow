using System;
using System.Collections.Generic;
using System.Linq;
using sailflow.utils;
using sailflow.data;
using mooSQL.data;
using sailflow.xml;
using sailflow.hosting;
using sailflow.run;
using sailflow.hooks;

namespace sailflow.run{
    /// <summary>
    /// 加签压栈：发起人 AI 即容器（直属 Task + 加签人子 AI 同级）；不改写父/节点 Leave。
    /// </summary>
    internal class NodeMediatorSignForward : NodeMediator
    {
        internal const string StackLeaveCollaborate = "Collaborate";

        internal NodeMediatorSignForward(ActivityForwardContext forwardContext, SQLBuilder kit, SailClient client)
            : base(forwardContext, kit, client)
        {
        }

        public override void ExecuteWorkItem(ActivityInstanceEntity activityInstance)
        {
            try
            {
                var controlParamSheet = base.ActivityForwardContext.ActivityResource.Context.ControlParameterSheet
                    ?? throw new InvalidOperationException("SignForward requires ControlParameterSheet.");
                var signForwardType = EnumHelper.ParseEnum<SignForwardTypeEnum>(controlParamSheet.SignForwardType);
                var resource = ActivityForwardContext.ActivityResource;
                var context = resource.Context;
                var current = base.ActivityForwardContext.FromActivityInstance
                    ?? throw new InvalidOperationException("SignForward requires FromActivityInstance.");

                var container = ResolveOrCreateContainer(current, signForwardType, controlParamSheet, resource, context);
                CreateSigneeChildren(container, resource, signForwardType);

                if (signForwardType == SignForwardTypeEnum.SignForwardBefore
                    || signForwardType == SignForwardTypeEnum.SignForwardBehind)
                {
                    var children = base.IActivityInstanceManager.GetActivityMulitipleInstanceWithState(
                        Kit,
                        container.ActivityInstanceId,
                        container.ProcessInstanceId,
                        null);
                    // 席位数 = 直属发起人 Task(1) + 加签子 AI
                    var seatCount = children.Count + 1;
                    container.CompleteOrder = seatCount;
                    container.LeaveJudgeParams = "{\"completeCount\":" + seatCount.ToString() + "}";
                    base.IActivityInstanceManager.Update(Kit, new ActivityInstanceEntity
                    {
                        ActivityInstanceId = container.ActivityInstanceId,
                        CompleteOrder = container.CompleteOrder,
                        LeaveJudgeParams = container.LeaveJudgeParams
                    });
                }
            }
            catch (System.Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// 扁平：在节点下新建发起人容器并迁 Task；已有席位 AI：升级为本容器；已是容器：只补 Leave/人。
        /// </summary>
        private ActivityInstanceEntity ResolveOrCreateContainer(
            ActivityInstanceEntity current,
            SignForwardTypeEnum signForwardType,
            ControlParameterSheet controlParamSheet,
            ActivityResource resource,
            FlowCommandContext context)
        {
            if (IActivityInstanceManager.IsSignForwardContainer(current))
            {
                ApplyStackLeaveOnContainer(current, signForwardType, controlParamSheet);
                base.IActivityInstanceManager.Update(Kit, new ActivityInstanceEntity
                {
                    ActivityInstanceId = current.ActivityInstanceId,
                    LeaveJudgeType = current.LeaveJudgeType,
                    LeaveJudgeParams = current.LeaveJudgeParams,
                    MergeType = current.MergeType
                });
                // 前加签再加人：发起人待办仍后置
                CloseInitiatorOpenTasksIfBefore(current, signForwardType, context);
                return current;
            }

            // 席位 AI（挂在父下）：升级为容器，保留直属 Task
            if (!string.IsNullOrEmpty(current.MainActInstanceId))
            {
                ApplyStackLeaveOnContainer(current, signForwardType, controlParamSheet);
                current.ComplexType = (short)ComplexTypeEnum.SignForward;
                current.SignForwardType = (short)signForwardType;
                if (string.IsNullOrEmpty(current.SignIds))
                {
                    current.SignIds = context.UserId;
                    current.SignNames = context.UserName;
                }
                // 容器保持可办（发起人直属 Task）；勿 Suspended
                if (current.ActivityState == (short)ActivityStateEnum.Suspended)
                    current.ActivityState = (short)ActivityStateEnum.Ready;
                base.IActivityInstanceManager.Update(Kit, new ActivityInstanceEntity
                {
                    ActivityInstanceId = current.ActivityInstanceId,
                    LeaveJudgeType = current.LeaveJudgeType,
                    LeaveJudgeParams = current.LeaveJudgeParams,
                    MergeType = current.MergeType,
                    ComplexType = current.ComplexType,
                    SignForwardType = current.SignForwardType,
                    SignIds = current.SignIds,
                    SignNames = current.SignNames,
                    ActivityState = current.ActivityState
                });
                EnsureInitiatorDirectTask(current, resource, signForwardType, context);
                CloseInitiatorOpenTasksIfBefore(current, signForwardType, context);
                return current;
            }

            // 扁平节点：抬席——新建容器挂到节点下，迁发起人 Task；节点 Leave 不动
            var node = current;
            var container = base.IActivityInstanceManager.CreateActivityInstanceObject(node);
            container.MainActInstanceId = node.ActivityInstanceId;
            container.FissionCohortId = node.FissionCohortId;
            container.SignIds = context.UserId;
            container.SignNames = context.UserName;
            container.ComplexType = (short)ComplexTypeEnum.SignForward;
            container.SignForwardType = (short)signForwardType;
            container.LeaveJudgeType = null;
            container.LeaveJudgeParams = null;
            ApplyStackLeaveOnContainer(container, signForwardType, controlParamSheet);
            container.ActivityState = (short)ActivityStateEnum.Ready;
            base.IActivityInstanceManager.Insert(Kit, container);

            RelocateInitiatorTaskToContainer(node, container, context);
            EnsureInitiatorDirectTask(container, resource, signForwardType, context);
            // 前加签：迁过来的待办须关闭，等 Sequence 唤醒后重开原 TaskId（EnsureDeferredInitiatorTask）
            CloseInitiatorOpenTasksIfBefore(container, signForwardType, context);
            return container;
        }

        /// <summary>
        /// 前加签期间发起人不应有打开待办；Closed + SignedForwardOut，唤醒时重开原 TaskId。
        /// </summary>
        private void CloseInitiatorOpenTasksIfBefore(
            ActivityInstanceEntity container,
            SignForwardTypeEnum signForwardType,
            FlowCommandContext context)
        {
            if (signForwardType != SignForwardTypeEnum.SignForwardBefore)
                return;

            var open = base.ITaskManager.GetTaskListByActivity(
                    Kit, container.ProcessInstanceId, container.ActivityInstanceId)
                .Where(t => string.Equals(t.SignId, context.UserId, StringComparison.OrdinalIgnoreCase)
                    && (t.TaskState == (short)TaskStateEnum.Waiting
                        || t.TaskState == (short)TaskStateEnum.Reading))
                .ToList();

            foreach (var t in open)
            {
                // 复合 where：办结打开待办 CAS（EndState Waiting|Reading）
                base.ITaskManager.EndTaskState(
                    Kit, t.TaskId, TaskStateEnum.Closed, context, TaskEndTypes.SignedForwardOut);
                var closed = base.ITaskManager.GetTask(Kit, t.TaskId);
                var activityInstance = closed?.ActivityInstanceId == null
                    ? container
                    : Sail.ManagerFactory.Activities.GetById(Kit, closed.ActivityInstanceId);
                Sail.CapabilityDispatcher.FireTaskLifecycle(
                    Kit, closed ?? t, activityInstance ?? container, context, TaskNotifyKind.Cancelled);
            }
        }

        private static void ApplyStackLeaveOnContainer(
            ActivityInstanceEntity container,
            SignForwardTypeEnum signForwardType,
            ControlParameterSheet controlParamSheet)
        {
            _ = controlParamSheet; // 并加签不再读宿主 Compare/Order；前/后席位数由压栈后回写
            container.LeaveJudgeType = StackLeaveCollaborate;
            container.LeaveJudgeParams = null;

            if (signForwardType == SignForwardTypeEnum.SignForwardBefore
                || signForwardType == SignForwardTypeEnum.SignForwardBehind)
            {
                container.MergeType = (short)MergeTypeEnum.Sequence;
            }
            else
            {
                container.MergeType = (short)MergeTypeEnum.Parallel;
                container.LeaveJudgeParams = "{\"completeRate\":1}";
            }
        }

        private void RelocateInitiatorTaskToContainer(
            ActivityInstanceEntity node,
            ActivityInstanceEntity container,
            FlowCommandContext context)
        {
            var taskId = ActivityForwardContext.TaskId;
            TaskEntity task = null;
            if (!string.IsNullOrEmpty(taskId))
                task = base.ITaskManager.GetTask(Kit, taskId);

            if (task == null)
            {
                var list = base.ITaskManager.GetTaskListByActivity(
                    Kit, node.ProcessInstanceId, node.ActivityInstanceId);
                task = list.FirstOrDefault(t =>
                    string.Equals(t.SignId, context.UserId, StringComparison.OrdinalIgnoreCase)
                    && (t.TaskState == (short)TaskStateEnum.Waiting
                        || t.TaskState == (short)TaskStateEnum.Reading));
            }

            if (task == null)
                return;

            task.ActivityInstanceId = container.ActivityInstanceId;
            task.ActivityId = container.ActivityId;
            task.ActivityName = container.ActivityName;
            base.ITaskManager.Update(Kit, new TaskEntity
            {
                TaskId = task.TaskId,
                ActivityInstanceId = container.ActivityInstanceId,
                ActivityId = container.ActivityId,
                ActivityName = container.ActivityName
            });
        }

        private void EnsureInitiatorDirectTask(
            ActivityInstanceEntity container,
            ActivityResource resource,
            SignForwardTypeEnum signForwardType,
            FlowCommandContext context)
        {
            var existing = base.ITaskManager.GetTaskListByActivity(
                    Kit, container.ProcessInstanceId, container.ActivityInstanceId)
                .Where(t => string.Equals(t.SignId, context.UserId, StringComparison.OrdinalIgnoreCase)
                    && (t.TaskState == (short)TaskStateEnum.Waiting
                        || t.TaskState == (short)TaskStateEnum.Reading
                        || t.TaskState == (short)TaskStateEnum.Completed))
                .ToList();

            if (existing.Count > 0)
                return;

            // 前加签：发起人直属 Task 后置创建（等 Sequence 唤醒）
            if (signForwardType == SignForwardTypeEnum.SignForwardBefore)
                return;

            var signer = new Performer(context.UserId, context.UserName);
            base.ITaskManager.Insert(Kit, container, signer, context);
        }

        private void CreateSigneeChildren(
            ActivityInstanceEntity container,
            ActivityResource resource,
            SignForwardTypeEnum signForwardType)
        {
            var activityId = base.ActivityForwardContext.CurrentActivity.ActivityId;
            if (!resource.NextActivityPerformers.TryGetValue(activityId, out var plist) || plist == null)
                plist = new PerformerList();

            for (var i = 0; i < plist.Count; i++)
            {
                var child = base.IActivityInstanceManager.CreateActivityInstanceObject(container);
                child.LeaveJudgeType = null;
                child.LeaveJudgeParams = null;
                child.ComplexType = null;
                child.SignIds = plist[i].UserId;
                child.SignNames = plist[i].UserName;
                child.GroupId = plist[i].GroupId;
                child.GroupName = plist[i].GroupName;
                child.GroupRole = plist[i].GroupRole;
                child.UnitId = plist[i].UnitId;
                child.UnitCode = plist[i].UnitCode;
                child.UnitName = plist[i].UnitName;
                child.MainActInstanceId = container.ActivityInstanceId;
                child.FissionCohortId = container.FissionCohortId;
                child.SignForwardType = (short)signForwardType;

                if (signForwardType == SignForwardTypeEnum.SignForwardBefore)
                {
                    child.CompleteOrder = (short)(i + 1);
                    if (i > 0)
                        child.ActivityState = (short)ActivityStateEnum.Suspended;
                }
                else if (signForwardType == SignForwardTypeEnum.SignForwardBehind)
                {
                    child.CompleteOrder = (short)(i + 2);
                    child.ActivityState = (short)ActivityStateEnum.Suspended;
                }
                else
                {
                    child.CompleteOrder = -1;
                }

                base.IActivityInstanceManager.Insert(Kit, child);
                base.ITaskManager.Insert(Kit, child, plist[i], resource.Context);
            }
        }
    }
}
