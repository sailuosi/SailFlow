using System;
using System.Collections.Generic;
using System.Linq;
using sailflow.utils;
using sailflow.data;
using mooSQL.data;
using sailflow.xml;
using sailflow.result;
using sailflow.hosting;
using sailflow.run;

namespace sailflow.run{
    /// <summary>
    /// 加签办结：容器内 TryCanLeave；Waiting 唤醒下一子；Passed 塌缩并折合一票上浮，仅节点 Passed 才 ContinueForward。
    /// </summary>
    internal class NodeMediatorMultiSignForward : NodeMediator
    {
        internal NodeMediatorMultiSignForward(ActivityForwardContext forwardContext, SQLBuilder kit, SailClient client)
            : base(forwardContext, kit, client)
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

                var command = ActivityForwardContext.ActivityResource.Context;
                if (!canContinueForwardCurrentNode && command != null)
                    command.FissionAwaitLeave = true;
                if (canContinueForwardCurrentNode && command?.FissionHoldContinue != true)
                {
                    ContinueForwardCurrentNode(ActivityForwardContext.IsNotParsedByTransition, this.Kit);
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

            // P2-N9：未解析转移不得 Continue；须走 Leave/容器判定
            if (base.ActivityForwardContext.IsNotParsedByTransition == true)
                return false;

            var from = base.LinkContext.FromActivityInstance;
            if (from == null)
                return false;

            // 容器直属 Task：不 Complete 容器 AI
            if (IActivityInstanceManager.IsSignForwardContainer(from))
            {
                return EvaluateContainerAndBubble(kit, from, from, activityResource, context);
            }

            // 叶子子 AI：完结叶子，再问父容器
            base.IActivityInstanceManager.Complete(kit, from.ActivityInstanceId, activityResource.Context);
            from.ActivityState = (short)ActivityStateEnum.Completed;
            ApplySeatApprovalBeforeLeave(kit, from, activityResource);

            if (string.IsNullOrEmpty(from.MainActInstanceId))
                return true;

            var container = base.IActivityInstanceManager.GetById(kit, from.MainActInstanceId);
            if (container == null)
                return true;

            if (!IActivityInstanceManager.IsSignForwardContainer(container))
            {
                var passedType = base.IActivityInstanceManager.EvaluateLeaveOnActivity(
                    kit, from, container);
                if (passedType == NodePassedTypeEnum.NotPassed)
                    return ApplyLeaveVetoAsReject(kit, activityResource, container);
                if (passedType == NodePassedTypeEnum.Passed)
                {
                    base.IActivityInstanceManager.Complete(kit, container, context);
                    base.IActivityInstanceManager.CancelUnCompletedMultipleInstance(
                        kit, container.ActivityInstanceId, context);
                    return true;
                }
                HandleSequenceWaiting(kit, container, from, activityResource, context);
                return false;
            }

            return EvaluateContainerAndBubble(kit, from, container, activityResource, context);
        }

        /// <summary>容器 Leave → Waiting 唤醒 / Passed 塌缩上浮。</summary>
        private bool EvaluateContainerAndBubble(
            SQLBuilder kit,
            ActivityInstanceEntity current,
            ActivityInstanceEntity container,
            ActivityResource activityResource,
            FlowCommandContext context)
        {
            var passedType = base.IActivityInstanceManager.EvaluateLeaveOnActivity(
                kit, current, container);

            // 前加签：末席同意时常因发起人席未重建被 Leave 判成 NotPassed；塌缩前先补建发起人待办
            if (passedType == NodePassedTypeEnum.NotPassed
                && TryRestoreBeforeSignInitiator(kit, container, activityResource, context))
            {
                base.WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.WaitingForCompletedMore;
                return false;
            }

            if (passedType == NodePassedTypeEnum.Passed
                || passedType == NodePassedTypeEnum.NotPassed)
            {
                return CollapseSignForwardAndBubbleLeave(
                    kit, container, activityResource, context,
                    passedType == NodePassedTypeEnum.Passed);
            }

            HandleSequenceWaiting(kit, container, current, activityResource, context);
            return false;
        }

        /// <summary>
        /// 前加签尽席且发起人尚无打开/已完成待办时补建；成功则返回 true（勿塌缩）。
        /// </summary>
        private bool TryRestoreBeforeSignInitiator(
            SQLBuilder kit,
            ActivityInstanceEntity container,
            ActivityResource activityResource,
            FlowCommandContext context)
        {
            if (!IActivityInstanceManager.IsSignForwardContainer(container))
                return false;
            if (container.SignForwardType != (short)SignForwardTypeEnum.SignForwardBefore)
                return false;

            var suspended = base.IActivityInstanceManager.GetActivityMulitipleInstanceWithState(
                    kit,
                    container.ActivityInstanceId,
                    container.ProcessInstanceId,
                    (short)ActivityStateEnum.Suspended)
                .ToList();
            if (suspended.Count > 0)
                return false;

            EnsureDeferredInitiatorTask(kit, container, activityResource, context);

            var signId = container.SignIds;
            if (string.IsNullOrEmpty(signId))
                return false;

            return base.ITaskManager.GetTaskListByActivity(
                    kit, container.ProcessInstanceId, container.ActivityInstanceId)
                .Any(t => string.Equals(t.SignId, signId, StringComparison.OrdinalIgnoreCase)
                    && (t.TaskState == (short)TaskStateEnum.Waiting
                        || t.TaskState == (short)TaskStateEnum.Reading));
        }

        /// <summary>
        /// 塌缩容器并折合一票上浮；返回是否应 ContinueForward（仅节点 Leave Passed）。
        /// </summary>
        internal bool CollapseSignForwardAndBubbleLeave(
            SQLBuilder kit,
            ActivityInstanceEntity container,
            ActivityResource activityResource,
            FlowCommandContext context,
            bool agreed)
        {
            container.ApprovalStatus = agreed
                ? (short)ApprovalStatusEnum.Agreed
                : (short)ApprovalStatusEnum.Refused;
            base.IActivityInstanceManager.Update(kit, new ActivityInstanceEntity
            {
                ActivityInstanceId = container.ActivityInstanceId,
                ApprovalStatus = container.ApprovalStatus
            });
            base.IActivityInstanceManager.Complete(kit, container, context);
            base.IActivityInstanceManager.CancelUnCompletedMultipleInstance(
                kit, container.ActivityInstanceId, context);

            // 无父：异常形态，视为可出
            if (string.IsNullOrEmpty(container.MainActInstanceId))
                return true;

            var parent = base.IActivityInstanceManager.GetById(kit, container.MainActInstanceId);
            if (parent == null)
                return true;

            // 父仍是加签容器 → 递归
            if (IActivityInstanceManager.IsSignForwardContainer(parent))
            {
                var parentPass = base.IActivityInstanceManager.EvaluateLeaveOnActivity(
                    kit, container, parent);
                // 嵌套前加签：内层塌缩后外层常因发起人席未重建判 NotPassed；先补建再等，勿当拒绝塌缩
                if (parentPass == NodePassedTypeEnum.NotPassed
                    && TryRestoreBeforeSignInitiator(kit, parent, activityResource, context))
                {
                    base.WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.WaitingForCompletedMore;
                    return false;
                }
                if (parentPass == NodePassedTypeEnum.Passed
                    || parentPass == NodePassedTypeEnum.NotPassed)
                {
                    return CollapseSignForwardAndBubbleLeave(
                        kit, parent, activityResource, context,
                        parentPass == NodePassedTypeEnum.Passed);
                }
                HandleSequenceWaiting(kit, parent, container, activityResource, context);
                return false;
            }

            // 父为节点（或 SignTogether 主）：问外层 Leave
            var nodePass = base.IActivityInstanceManager.EvaluateLeaveOnActivity(
                kit, container, parent);

            if (nodePass == NodePassedTypeEnum.NotPassed)
                return ApplyLeaveVetoAsReject(kit, activityResource, parent);

            if (nodePass == NodePassedTypeEnum.Passed)
            {
                if (parent.ComplexType == (short)ComplexTypeEnum.SignTogether)
                {
                    base.IActivityInstanceManager.Complete(kit, parent, context);
                    base.IActivityInstanceManager.CancelUnCompletedMultipleInstance(
                        kit, parent.ActivityInstanceId, context);
                    return true;
                }

                CompleteActivityInstance(parent.ActivityInstanceId, context, kit);
                base.LinkContext.FromActivityInstance = parent;
                base.LinkContext.FromActivityInstance.ActivityState = (short)ActivityStateEnum.Completed;
                return true;
            }

            base.WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.WaitingForCompletedMore;
            return false;
        }

        private void HandleSequenceWaiting(
            SQLBuilder kit,
            ActivityInstanceEntity container,
            ActivityInstanceEntity fromChild,
            ActivityResource activityResource,
            FlowCommandContext context)
        {
            var mergeType = container.MergeType ?? (short)MergeTypeEnum.Parallel;
            if (mergeType == (short)MergeTypeEnum.Sequence)
            {
                var suspended = base.IActivityInstanceManager.GetActivityMulitipleInstanceWithState(
                        kit,
                        container.ActivityInstanceId,
                        container.ProcessInstanceId,
                        (short)ActivityStateEnum.Suspended)
                    .OrderBy(a => a.CompleteOrder ?? 0)
                    .ToList();

                if (suspended.Count > 0)
                {
                    var next = suspended[0];
                    if (!base.IActivityInstanceManager.TryResumeFromSuspended(kit, next, context))
                    {
                        base.WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.WaitingForCompletedMore;
                    }
                    else
                    {
                        base.FireActivityReady(kit, next, context);

                        container.NextStepPerformers = NextStepUtility.SerializeNextStepPerformers(
                            activityResource.Context.NextActivityPerformers,
                            Sail.JsonSerializer);
                        base.IActivityInstanceManager.Update(kit, new ActivityInstanceEntity
                        {
                            ActivityInstanceId = container.ActivityInstanceId,
                            NextStepPerformers = container.NextStepPerformers
                        });
                        base.WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.ForwardToNextSequenceTask;
                    }
                }
                else
                {
                    // 前加签：子席已尽，补建发起人直属 Task
                    EnsureDeferredInitiatorTask(kit, container, activityResource, context);
                    base.WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.WaitingForCompletedMore;
                }
            }
            else
            {
                container.NextStepPerformers = NextStepUtility.SerializeNextStepPerformers(
                    activityResource.Context.NextActivityPerformers,
                    Sail.JsonSerializer);
                base.IActivityInstanceManager.Update(kit, new ActivityInstanceEntity
                {
                    ActivityInstanceId = container.ActivityInstanceId,
                    NextStepPerformers = container.NextStepPerformers
                });
                base.WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.WaitingForCompletedMore;
            }
        }

        private void EnsureDeferredInitiatorTask(
            SQLBuilder kit,
            ActivityInstanceEntity container,
            ActivityResource activityResource,
            FlowCommandContext context)
        {
            if (!IActivityInstanceManager.IsSignForwardContainer(container))
                return;
            if (container.SignForwardType != (short)SignForwardTypeEnum.SignForwardBefore)
                return;

            var signId = container.SignIds;
            if (string.IsNullOrEmpty(signId))
                return;

            var existing = base.ITaskManager.GetTaskListByActivity(
                    kit, container.ProcessInstanceId, container.ActivityInstanceId)
                .Any(t => string.Equals(t.SignId, signId, StringComparison.OrdinalIgnoreCase)
                    && (t.TaskState == (short)TaskStateEnum.Waiting
                        || t.TaskState == (short)TaskStateEnum.Reading
                        || t.TaskState == (short)TaskStateEnum.Completed));
            if (existing)
                return;

            var parked = base.ITaskManager.GetTaskListByActivity(
                    kit, container.ProcessInstanceId, container.ActivityInstanceId)
                .Where(t => string.Equals(t.SignId, signId, StringComparison.OrdinalIgnoreCase)
                    && t.TaskState == (short)TaskStateEnum.Closed
                    && string.Equals(t.EndType, TaskEndTypes.SignedForwardOut, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(t => t.UpdatedDateTime ?? t.CreatedDateTime ?? DateTime.MinValue)
                .FirstOrDefault();

            if (parked != null)
                base.ITaskManager.ReopenParkedTask(kit, parked.TaskId, activityResource.Context);
            else
            {
                var performer = new Performer(signId, container.SignNames);
                base.ITaskManager.Insert(kit, container, performer, activityResource.Context);
            }

            base.FireActivityReady(kit, container, context);
        }
    }
}
