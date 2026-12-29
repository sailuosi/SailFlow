using System;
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
    /// 会签子节点执行：办结只问 Leave；串行 Waiting 仅唤醒下一挂起子。
    /// </summary>
    internal class NodeMediatorMultiSignTogether : NodeMediator
    {
        internal NodeMediatorMultiSignTogether(ActivityForwardContext forwardContext, SQLBuilder kit, SailClient client)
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

            base.IActivityInstanceManager.Complete(kit, base.LinkContext.FromActivityInstance.ActivityInstanceId, activityResource.Context);
            base.LinkContext.FromActivityInstance.ActivityState = (short)ActivityStateEnum.Completed;
            ApplySeatApprovalBeforeLeave(kit, base.LinkContext.FromActivityInstance, activityResource);

            var complexType = base.LinkContext.FromActivity?.MultiSignDetail?.ComplexType;
            if (complexType != ComplexTypeEnum.SignTogether
                || string.IsNullOrEmpty(base.LinkContext.FromActivityInstance.MainActInstanceId))
                return true;

            var mainActivityInstance = base.IActivityInstanceManager.GetById(
                kit, base.LinkContext.FromActivityInstance.MainActInstanceId);
            if (mainActivityInstance == null)
                throw new WfRuntimeException(
                    "SignTogether main activity instance missing: "
                    + base.LinkContext.FromActivityInstance.MainActInstanceId);

            var passed = base.IActivityInstanceManager.EvaluateLeaveOnActivity(
                kit,
                base.LinkContext.FromActivityInstance,
                mainActivityInstance);

            if (passed == NodePassedTypeEnum.NotPassed)
                return ApplyLeaveVetoAsReject(kit, activityResource, mainActivityInstance);

            if (passed == NodePassedTypeEnum.Passed)
            {
                base.IActivityInstanceManager.Complete(kit, mainActivityInstance, context);
                base.IActivityInstanceManager.CancelUnCompletedMultipleInstance(
                    kit, mainActivityInstance.ActivityInstanceId, context);
                base.LinkContext.FromActivityInstance = mainActivityInstance;
                return true;
            }

            HandleSequenceWaiting(kit, mainActivityInstance, activityResource, context);
            return false;
        }

        private void HandleSequenceWaiting(
            SQLBuilder kit,
            ActivityInstanceEntity mainActivityInstance,
            ActivityResource activityResource,
            FlowCommandContext context)
        {
            var mergeType = mainActivityInstance.MergeType
                ?? (short)(base.LinkContext.FromActivity?.MultiSignDetail?.MergeType ?? MergeTypeEnum.Parallel);

            if (mergeType == (short)MergeTypeEnum.Sequence)
            {
                var suspended = base.IActivityInstanceManager.GetActivityMulitipleInstanceWithState(
                        kit,
                        mainActivityInstance.ActivityInstanceId,
                        mainActivityInstance.ProcessInstanceId,
                        (short)ActivityStateEnum.Suspended)
                    .OrderBy(a => a.CompleteOrder ?? 0)
                    .ToList();

                if (suspended.Count > 0)
                {
                    var next = suspended[0];
                    if (!base.IActivityInstanceManager.TryResumeFromSuspended(kit, next, context))
                    {
                        base.WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.WaitingForCompletedMore;
                        return;
                    }
                    base.FireActivityReady(kit, next, context);

                    mainActivityInstance.NextStepPerformers = NextStepUtility.SerializeNextStepPerformers(
                        activityResource.Context.NextActivityPerformers,
                        Sail.JsonSerializer);
                    base.IActivityInstanceManager.Update(kit, new ActivityInstanceEntity
                    {
                        ActivityInstanceId = mainActivityInstance.ActivityInstanceId,
                        NextStepPerformers = mainActivityInstance.NextStepPerformers
                    });
                    base.WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.ForwardToNextSequenceTask;
                    return;
                }
            }

            mainActivityInstance.NextStepPerformers = NextStepUtility.SerializeNextStepPerformers(
                activityResource.Context.NextActivityPerformers,
                Sail.JsonSerializer);
            base.IActivityInstanceManager.Update(kit, new ActivityInstanceEntity
            {
                ActivityInstanceId = mainActivityInstance.ActivityInstanceId,
                NextStepPerformers = mainActivityInstance.NextStepPerformers
            });
            base.WfNodeMediatedResult.Feedback = WfNodeMediatedFeedback.WaitingForCompletedMore;
        }
    }
}
