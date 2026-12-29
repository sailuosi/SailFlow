using System;
using System.Linq;
using sailflow.data;
using mooSQL.data;
using sailflow.utils;
using sailflow.events;
using sailflow.xml;
using sailflow.assignee;
using sailflow.hosting;
using sailflow.run;
using sailflow.hooks;
using sailflow.result;

namespace sailflow.run{
    /// <summary>
    /// 任务节点执行器（扁平席位；含外层 Leave + 加签子树淹没）。
    /// </summary>
    internal class NodeMediatorTask : NodeMediator
    {
        internal NodeMediatorTask(ActivityForwardContext forwardContext, SQLBuilder kit, SailClient client)
            : base(forwardContext, kit, client)
        {
        }

        internal NodeMediatorTask(SQLBuilder kit, SailClient client)
            : base(kit, client)
        {
        }

        public override void ExecuteWorkItem(ActivityInstanceEntity activityInstance)
        {
            try
            {
                OnBeforeExecuteWorkItem();

                bool canContinueForwardCurrentNode = CompleteWorkItem(ActivityForwardContext.TaskId,
                    ActivityForwardContext.ActivityResource,
                    this.Kit);

                OnAfterExecuteWorkItem();

                if (!canContinueForwardCurrentNode && ActivityForwardContext.ActivityResource?.Context != null)
                    ActivityForwardContext.ActivityResource.Context.FissionAwaitLeave = true;
                if (canContinueForwardCurrentNode)
                {
                    var cmd = ActivityForwardContext.ActivityResource?.Context ?? FlowCommandAmbient.Current;
                    if (!FissionRuntime.ShouldHoldContinue(Sail, Kit, activityInstance, cmd)
                        && cmd?.FissionHoldContinue != true)
                    {
                        ContinueForwardCurrentNode(ActivityForwardContext.IsNotParsedByTransition, this.Kit);
                    }
                }
            }
            catch (System.Exception)
            {
                throw;
            }
        }

        internal bool CompleteWorkItem(string taskId,
            ActivityResource activityResource,
            SQLBuilder kit)
        {
            FlowCommandContext context = new FlowCommandContext
            {
                UserId = activityResource.Context.UserId,
                UserName = activityResource.Context.UserName
            };

            if (taskId != null)
            {
                if (base.ITaskManager.TryCompleteAsDelegationReturn(
                        kit, taskId, activityResource.Context))
                    return false;

                base.ITaskManager.Complete(kit, taskId, activityResource.Context);
            }

            var from = base.LinkContext.FromActivityInstance;
            if (from == null)
                return false;

            // 多席 / 有 Leave / 有直属加签子：走 TryCanLeave，勿盲 Complete
            var children = base.IActivityInstanceManager.GetValidActivityInstanceListOfMI(
                kit, from.ActivityInstanceId, from.ProcessInstanceId);
            var directTasks = base.ITaskManager.GetTaskListByActivity(
                kit, from.ProcessInstanceId, from.ActivityInstanceId);
            var approverTasks = directTasks
                .Where(t => t != null && AssigneeRoleHelper.EntersLeaveSeats(t.AssigneeRole))
                .ToList();
            var needsLeave = !string.IsNullOrEmpty(from.LeaveJudgeType)
                || children.Count > 0
                || approverTasks.Count > 1;

            if (needsLeave)
            {
                ApplySeatApprovalBeforeLeave(kit, from, activityResource);
                var passed = base.IActivityInstanceManager.EvaluateLeaveOnActivity(
                    kit, from, from);

                if (passed == NodePassedTypeEnum.NeedToBeMoreApproved
                    || passed == NodePassedTypeEnum.Default)
                {
                    base.WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.WaitingForCompletedMore;
                    return false;
                }

                if (passed == NodePassedTypeEnum.NotPassed)
                {
                    // ApprovalOrSplit 拒绝边是网关分流，不是 RejectMode 落点
                    if (TryCompleteLeaveVetoForApprovalOr(kit, from, activityResource.Context))
                        return from.CanNotRenewInstance == 0;
                    return ApplyLeaveVetoAsReject(kit, activityResource, from);
                }

                // Passed
                CompleteActivityInstance(from.ActivityInstanceId, context, kit);
                from.ActivityState = (short)ActivityStateEnum.Completed;
                return from.CanNotRenewInstance == 0;
            }

            CompleteActivityInstance(from.ActivityInstanceId, context, kit);
            from.ActivityState = (short)ActivityStateEnum.Completed;
            return from.CanNotRenewInstance == 0;
        }

        public override void CreateActivityTaskTransitionInstance(Activity toActivity,
            ProcessInstanceEntity processInstance,
            ActivityInstanceEntity fromActivityInstance,
            string transitionId,
            TransitionTypeEnum transitionType,
            TransitionFlyingTypeEnum flyingType,
            ActivityResource activityResource,
            SQLBuilder kit)
        {
            Boolean isParallel = false;
            bool functionalSplit = false;
            if (fromActivityInstance.ActivityType == (short)ActivityTypeEnum.GatewayNode)
            {
                var processModel = Sail.ProcessModelFactory.CreateByProcessInstance(kit, processInstance);
                var activityNode = processModel.GetActivity(fromActivityInstance.ActivityId);
                isParallel = processModel.IsAndSplitMI(activityNode);
                functionalSplit = activityNode.GatewayDetail?.DirectionType is GatewayDirectionEnum.AndSplit or GatewayDirectionEnum.OrSplit;
            }

            if (isParallel)
            {
                ActivityInstanceEntity entity = null;
                var plist = AssigneeRoleHelper.HostPerformers(
                    activityResource.NextActivityPerformers[toActivity.ActivityId]);

                for (var i = 0; i < plist.Count; i++)
                {
                    entity = base.CreateActivityInstanceObject(toActivity, processInstance, activityResource.Context);
                    if (!string.IsNullOrWhiteSpace(fromActivityInstance?.FissionCohortId))
                        entity.FissionCohortId = fromActivityInstance.FissionCohortId;
                    entity.SignIds = plist[i].UserId;
                    entity.SignNames = plist[i].UserName;
                    entity.GroupId = plist[i].GroupId;
                    entity.GroupName = plist[i].GroupName;
                    entity.GroupRole = plist[i].GroupRole;
                    entity.UnitId = plist[i].UnitId;
                    entity.UnitCode = plist[i].UnitCode;
                    entity.UnitName = plist[i].UnitName;
                    entity.ActivityState = (short)ActivityStateEnum.Ready;

                    entity.ActivityInstanceId = base.IActivityInstanceManager.Insert(kit, entity);

                    base.ITaskManager.Insert(kit, entity, plist[i], activityResource.Context);

                    InsertTransitionInstance(processInstance,
                        transitionId,
                        fromActivityInstance,
                        entity,
                        transitionType,
                        flyingType,
                        activityResource.Context,
                        kit);
                }
                if (entity != null)
                    FissionRuntime.BindGatewayExit(Sail, kit, entity);
            }
            else
            {
                var toActivityInstance = base.CreateActivityInstanceObject(toActivity, processInstance, activityResource.Context);
                if (!string.IsNullOrWhiteSpace(fromActivityInstance?.FissionCohortId))
                    toActivityInstance.FissionCohortId = fromActivityInstance.FissionCohortId;

                WriteBackSrcOrgInformation(toActivityInstance, fromActivityInstance, kit);

                toActivityInstance.ActivityState = (short)ActivityStateEnum.Ready;
                toActivityInstance = GenerateActivitySignInfo(toActivityInstance, activityResource);

                base.IActivityInstanceManager.Insert(kit, toActivityInstance);

                if (functionalSplit)
                    FissionRuntime.StartBranch(Sail, kit, processInstance, fromActivityInstance, toActivityInstance);
                base.CreateNewTask(toActivityInstance, activityResource, kit);
                if (!functionalSplit && fromActivityInstance.ActivityType == (short)ActivityTypeEnum.GatewayNode)
                    FissionRuntime.BindGatewayExit(Sail, kit, toActivityInstance);
                InsertTransitionInstance(processInstance,
                    transitionId,
                    fromActivityInstance,
                    toActivityInstance,
                    transitionType,
                    flyingType,
                    activityResource.Context,
                    kit);
            }
        }

        private void WriteBackSrcOrgInformation(ActivityInstanceEntity toActivityInstance,
            ActivityInstanceEntity fromActivityInstance,
            SQLBuilder kit)
        {
            if (fromActivityInstance.BackSrcActInstanceId != null)
            {
                var backSrcActivityInstance = base.IActivityInstanceManager.GetById(kit, fromActivityInstance.BackSrcActInstanceId);
                toActivityInstance.BackSrcActInstanceId = backSrcActivityInstance.BackSrcActInstanceId;
                toActivityInstance.BackOrgActInstanceId = backSrcActivityInstance.BackOrgActInstanceId;
            }
        }
    }
}
