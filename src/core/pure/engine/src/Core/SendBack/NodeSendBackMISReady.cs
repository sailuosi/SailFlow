using sailflow.hosting;

using sailflow.data;
using mooSQL.data;
using sailflow.utils;


namespace sailflow.run{
    /// <summary>
    /// 任务类型的退回处理器
    /// 串行会签，第一个节点处于待办
    /// </summary>
    internal class NodeSendBackMISReady : NodeSendBack
    {
        internal NodeSendBackMISReady(SendBackOperation sendbackOperation, SQLBuilder kit, SailClient client)
            : base(sendbackOperation, kit, client)
        {

        }

        /// <summary>
        /// 执行方法
        /// </summary>
        public override void Execute()
        {
            var context = base.SendBackOperation.ActivityResource.Context;
            var runningNode = base.SendBackOperation.BackwardFromActivityInstance;
            var runningMainNode = base.IActivityInstanceManager.GetById(Kit, runningNode.MainActInstanceId);
            var previousActivityInstance = base.IActivityInstanceManager.GetPreviousActivityInstanceSimple(Kit, runningNode, base.SendBackOperation.BackwardToTaskActivity.ActivityId);
            base.InvalidateWithdrawnHandling(Kit, previousActivityInstance);

            //创建撤销到上一步的节点记录
            //Create a node record to sendback to the previous step
            var transitionType = base.SendBackOperation.BackwardType == BackwardTypeEnum.Withdrawed
                ? TransitionTypeEnum.Withdrawed
                : TransitionTypeEnum.Sendback;
            CreateBackwardActivityTaskTransitionOfLastMultipleInstance(base.SendBackOperation.ProcessInstance,
                runningMainNode,
                previousActivityInstance,
                base.SendBackOperation.BackwardType,
                transitionType,
                TransitionFlyingTypeEnum.NotFlying,
                base.SendBackOperation.ActivityResource,
                base.Kit);

            //如果上一步节点也是会签节点，更新主节点状态为运行状态
            //If the previous node is also a co signing node, update the main node status to running status
            if (previousActivityInstance.ActivityType == (short)ActivityTypeEnum.MultiSignNode)
            {
                base.IActivityInstanceManager.Rerun(Kit, previousActivityInstance.MainActInstanceId, context);
            }
        }

        /// <summary>
        /// 最后一个会签多实例子节点的撤销操作
        /// </summary>
        internal void CreateBackwardActivityTaskTransitionOfLastMultipleInstance(ProcessInstanceEntity processInstance,
            ActivityInstanceEntity fromActivityInstance,
            ActivityInstanceEntity originalBackwardToActivityInstance,
            BackwardTypeEnum backwardType,
            TransitionTypeEnum transitionType,
            TransitionFlyingTypeEnum flyingType,
            ActivityResource activityResource,
            SQLBuilder kit)
        {
            var rollbackPreviousActivityInstance = base.CreateBackwardToActivityInstanceObject(processInstance,
                backwardType,
                fromActivityInstance.ActivityInstanceId,
                originalBackwardToActivityInstance.ActivityInstanceId,
                activityResource.Context);

            rollbackPreviousActivityInstance.ActivityState = (short)ActivityStateEnum.Ready;
            rollbackPreviousActivityInstance.MainActInstanceId = originalBackwardToActivityInstance.MainActInstanceId;
            rollbackPreviousActivityInstance.CompleteOrder = originalBackwardToActivityInstance.CompleteOrder;
            rollbackPreviousActivityInstance.ComplexType = originalBackwardToActivityInstance.ComplexType;
            rollbackPreviousActivityInstance.SignForwardType = originalBackwardToActivityInstance.SignForwardType;
            //人员来自步骤列表的用户数据
            //User data of performer from the step list
            rollbackPreviousActivityInstance.SignIds = base.SendBackOperation.BackwardToTaskPerformer.UserId;     
            rollbackPreviousActivityInstance.SignNames = base.SendBackOperation.BackwardToTaskPerformer.UserName;

            base.IActivityInstanceManager.Insert(kit, rollbackPreviousActivityInstance);

            base.ITaskManager.Insert(kit, rollbackPreviousActivityInstance, base.SendBackOperation.BackwardToTaskPerformer, activityResource.Context);

            base.InsertTransitionInstance(processInstance,
                fromActivityInstance,
                rollbackPreviousActivityInstance,
                transitionType,
                flyingType,
                activityResource.Context,
                kit);
        }
    }
}
