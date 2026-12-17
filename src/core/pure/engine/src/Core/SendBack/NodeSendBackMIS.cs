using sailflow.hosting;

using sailflow.data;
using mooSQL.data;
using sailflow.utils;




namespace sailflow.run{
    /// <summary>
    /// 串行会签内部退回处理
    /// </summary>
    internal class NodeSendBackMIS : NodeSendBack
    {
        internal NodeSendBackMIS(SendBackOperation sendbackOperation, SQLBuilder kit, SailClient client)
            : base(sendbackOperation, kit, client)
        {

        }

        /// <summary>
        /// 执行方法
        /// </summary>
        public override void Execute()
        {
            var runningNode = base.SendBackOperation.BackwardFromActivityInstance;
            //创建撤销到上一步的节点记录
            //Create a node record to undo to the previous step
            var psc = Sail.ManagerFactory.PreviousSteps;
            var previousAdjacentBrotherNode = psc.GetPreviousOfMultipleInstanceNode(
                runningNode.MainActInstanceId,
                runningNode.ActivityInstanceId,
                runningNode.CompleteOrder.Value);

            CreateBackwardActivityTaskOfInnerMultipleInstance(this.SendBackOperation.ProcessInstance,
                previousAdjacentBrotherNode,
                base.SendBackOperation.BackwardType,
                base.SendBackOperation.BackwardFromActivityInstance.ActivityInstanceId,
                base.SendBackOperation.ActivityResource,
                base.Kit);

            // P2-N10：克隆 Suspended 前取消当前 Running 子及打开待办，避免双待办
            var ctx = base.SendBackOperation.ActivityResource.Context;
            base.ITaskManager.CloseOpenApproverTasksOnActivity(Kit, runningNode, ctx);
            base.IActivityInstanceManager.Cancel(Kit, runningNode.ActivityInstanceId, ctx);

            //创建新的一条待办状态的记录，用于下次执行
            //Create a new record of pending status for the next execution
            var newSuspendNode = base.IActivityInstanceManager.CreateActivityInstanceObject(runningNode);
            newSuspendNode.ActivityState = (short)ActivityStateEnum.Suspended;
            newSuspendNode.MainActInstanceId = runningNode.MainActInstanceId;
            newSuspendNode.CompleteOrder = runningNode.CompleteOrder;
            newSuspendNode.ComplexType = runningNode.ComplexType;
            newSuspendNode.SignForwardType = runningNode.SignForwardType;
            newSuspendNode.SignIds = runningNode.SignIds;
            newSuspendNode.SignNames = runningNode.SignNames;

            base.IActivityInstanceManager.Insert(Kit, newSuspendNode);

            //同时为此活动实例，创建新的任务
            //At the same time, create a new task for this activity instance
            base.ITaskManager.Renew(Kit, runningNode, newSuspendNode, base.SendBackOperation.ActivityResource.Context);
        }

        /// <summary>
        /// 创建多实例节点之间回滚时的活动实例，任务数据
        /// </summary>
        internal void CreateBackwardActivityTaskOfInnerMultipleInstance(ProcessInstanceEntity processInstance,
            ActivityInstanceEntity originalBackwardToActivityInstance,
            BackwardTypeEnum backwardType,
            string backSrcActivityInstanceId,
            ActivityResource activityResource,
            SQLBuilder kit)
        {
            var rollbackPreviousActivityInstance = base.CreateBackwardToActivityInstanceObject(processInstance,
                backwardType,
                backSrcActivityInstanceId,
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

            base.ITaskManager.Insert(Kit, rollbackPreviousActivityInstance, base.SendBackOperation.BackwardToTaskPerformer, activityResource.Context);
        }
    }
}
