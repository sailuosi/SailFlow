using sailflow.hosting;

using sailflow.data;
using mooSQL.data;
using sailflow.utils;


namespace sailflow.run{
    /// <summary>
    /// 会签类型的退回处理器
    /// 最后一个会签多实例子节点的撤销操作
    /// </summary>
    internal class NodeSendBackToMISPrevious : NodeSendBack
    {
        internal NodeSendBackToMISPrevious(SendBackOperation sendbackOperation, SQLBuilder kit, SailClient client)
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
            var previousActivityInstance = base.IActivityInstanceManager.GetPreviousActivityInstanceSimple(Kit, runningNode, base.SendBackOperation.BackwardToTaskActivity.ActivityId);
            base.InvalidateWithdrawnHandling(Kit, previousActivityInstance);

            //只退回到最后一个实例子节点的办理位置
            //Only return to the processing location of the last example node
            var transitionType = base.SendBackOperation.BackwardType == BackwardTypeEnum.Withdrawed
                ? TransitionTypeEnum.Withdrawed
                : TransitionTypeEnum.Sendback;
            CreateBackwardActivityTaskTransitionOfLastMultipleInstance(base.SendBackOperation.ProcessInstance,
                base.SendBackOperation.BackwardFromActivityInstance,
                previousActivityInstance,
                base.SendBackOperation.BackwardType,
                transitionType,
                TransitionFlyingTypeEnum.NotFlying,
                base.SendBackOperation.ActivityResource,
                base.Kit);

            //更新主节点状态从完成状态->挂起状态
            //Update the status of the master node from completed state to suspended state
            base.IActivityInstanceManager.Resuspend(Kit, previousActivityInstance.MainActInstanceId, base.SendBackOperation.ActivityResource.Context);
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
            //创建回滚到的节点信息
            //Create rollback to node information
            var rollbackPreviousActivityInstance = base.IActivityInstanceManager.CreateBackwardActivityInstanceObject(processInstance.BizChannel,
                processInstance.BizPK,
                processInstance.BizCode,
                processInstance.ProcessInstanceId,
                processInstance.ProcessId,
                this.SendBackOperation.BackwardToTaskActivity,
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
            //User data of personnel from the step list
            rollbackPreviousActivityInstance.SignIds = base.SendBackOperation.BackwardToTaskPerformer.UserId;     
            rollbackPreviousActivityInstance.SignNames = base.SendBackOperation.BackwardToTaskPerformer.UserName;

            base.IActivityInstanceManager.Insert(kit, rollbackPreviousActivityInstance);

            base.ITaskManager.Insert(kit, rollbackPreviousActivityInstance, base.SendBackOperation.BackwardToTaskPerformer, activityResource.Context);

            base.InsertTransitionInstance(processInstance,
                fromActivityInstance,
                rollbackPreviousActivityInstance,
                transitionType,
                flyingType,
                this.SendBackOperation.ActivityResource.Context,
                kit);
        }
    }
}
