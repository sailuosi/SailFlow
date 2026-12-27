using System;

using sailflow.data;
using mooSQL.data;

using sailflow.utils;
using sailflow.xml;
using sailflow.hosting;


namespace sailflow.run{
    /// <summary>
    /// B · 退回节点执行编排袋（L-Cmd）。对 A Managers 只读转发，不缓存字段。
    /// </summary>
    internal abstract class NodeSendBack : INodeSendBack
    {
        #region Property and Constructor
        internal NodeSendBack(SendBackOperation sendbackOperation, SQLBuilder kit, SailClient client)
        {
            Sail = client ?? throw new ArgumentNullException(nameof(client));
            _sendBackOperation = sendbackOperation;
            _kit = kit;
        }

        private SQLBuilder _kit;
        protected SQLBuilder Kit {  get { return _kit; } }

        private SendBackOperation _sendBackOperation;
        protected SendBackOperation SendBackOperation { get { return _sendBackOperation; } }

        protected SailClient Sail { get; }

        protected IActivityInstanceManager IActivityInstanceManager => Sail.ManagerFactory.Activities;

        protected ITaskManager ITaskManager => Sail.ManagerFactory.Tasks;

        protected ITransitionInstanceManager ITransitionInstanceManager => Sail.ManagerFactory.Transitions;
        #endregion

        #region Abstract Method
        public abstract void Execute();
        #endregion

        /// <summary>
        /// 创建退回类型的活动实例对象
        /// </summary>
        protected ActivityInstanceEntity CreateBackwardToActivityInstanceObject(ProcessInstanceEntity processInstance,
            BackwardTypeEnum backwardType,
            string backSrcActivityInstanceId,
            string backOrgActivityInstanceId,
            FlowCommandContext context)
        {
            ActivityInstanceEntity entity = IActivityInstanceManager.CreateBackwardActivityInstanceObject(
                processInstance.BizChannel,
                processInstance.BizPK,
                processInstance.BizCode,
                processInstance.ProcessInstanceId,
                processInstance.ProcessId,
                this.SendBackOperation.BackwardToTaskActivity,
                backwardType,
                backSrcActivityInstanceId,
                backOrgActivityInstanceId,
                context);

            return entity;
        }


        /// <summary>
        /// 插入连线实例的方法
        /// </summary>
        internal virtual string InsertTransitionInstance(ProcessInstanceEntity processInstance,
            ActivityInstanceEntity fromActivityInstance,
            ActivityInstanceEntity toActivityInstance,
            TransitionTypeEnum transitionType,
            TransitionFlyingTypeEnum flyingType,
            FlowCommandContext context,
            SQLBuilder kit)
        {
            var transition = SendBackOperation.ProcessModel.GetForwardTransition(toActivityInstance.ActivityId,
                fromActivityInstance.ActivityId);
            var transitionId = transition != null ? transition.TransitionId : WfDefine.WF_XPDL_SEND_BACK_UNKNOWN_GUID;
            var transitionInstanceObject = this.ITransitionInstanceManager.CreateTransitionInstanceObject(processInstance,
                transitionId,
                fromActivityInstance,
                toActivityInstance,
                transitionType,
                flyingType,
                context,
                (byte)ConditionParseResultEnum.Passed);
            var newId = this.ITransitionInstanceManager.Insert(kit, transitionInstanceObject);

            return newId;
        }

        /// <summary>
        /// 创建退回时的流转节点对象、任务和转移数据
        /// </summary>
        internal void CreateBackwardActivityTaskTransitionInstance(ProcessInstanceEntity processInstance,
            ActivityInstanceEntity fromActivityInstance,
            Activity backwardToTaskActivity,
            BackwardTypeEnum backwardType,
            TransitionTypeEnum transitionType,
            TransitionFlyingTypeEnum flyingType,
            ActivityResource activityResource,
            SQLBuilder kit)
        {
            var previousActivityInstance = this.IActivityInstanceManager.GetPreviousActivityInstanceSimple(kit, fromActivityInstance, backwardToTaskActivity.ActivityId);

            if (previousActivityInstance == null)
            {
                throw new WorkflowException(Sail.Messages.GetEngineMessage("nodesendback.CreateBackwardActivityTaskTransitionInstance.error"));
            }

            InvalidateWithdrawnHandling(kit, previousActivityInstance);

            var toActivityInstance = this.IActivityInstanceManager.CreateBackwardActivityInstanceObject(
               processInstance.BizChannel,
               processInstance.BizPK,
               processInstance.BizCode,
               processInstance.ProcessInstanceId,
               processInstance.ProcessId,
               backwardToTaskActivity,
               backwardType,
               fromActivityInstance.ActivityInstanceId,
               previousActivityInstance.ActivityInstanceId,
               activityResource.Context);

            toActivityInstance.ActivityState = (short)ActivityStateEnum.Ready;
            //人员来自步骤列表的用户数据
            //User data of personnel from the step list
            toActivityInstance.SignIds = SendBackOperation.BackwardToTaskPerformer.UserId;
            toActivityInstance.SignNames = SendBackOperation.BackwardToTaskPerformer.UserName;

            this.IActivityInstanceManager.Insert(kit, toActivityInstance);

            this.ITaskManager.Insert(kit, toActivityInstance, SendBackOperation.BackwardToTaskPerformer, activityResource.Context);

            InsertTransitionInstance(processInstance,
                fromActivityInstance,
                toActivityInstance,
                transitionType,
                flyingType,
                this.SendBackOperation.ActivityResource.Context,
                kit);
        }

        /// <summary>撤回：作废落点席被收回的发送、墙上痕迹与无边投票。</summary>
        protected void InvalidateWithdrawnHandling(SQLBuilder kit, ActivityInstanceEntity restored)
        {
            if (SendBackOperation.BackwardType != BackwardTypeEnum.Withdrawed)
                return;
            if (kit == null || restored == null || string.IsNullOrWhiteSpace(restored.ActivityInstanceId))
                return;

            var processId = !string.IsNullOrWhiteSpace(restored.ProcessId)
                ? restored.ProcessId
                : SendBackOperation.ProcessInstance?.ProcessId;
            if (string.IsNullOrWhiteSpace(processId))
                return;

            ITransitionInstanceManager.InvalidateOpinionTracksByFromActivityInstance(
                kit, processId, restored.ActivityInstanceId);

            if (!string.IsNullOrWhiteSpace(restored.MainActInstanceId)
                && !string.Equals(restored.MainActInstanceId, restored.ActivityInstanceId, StringComparison.OrdinalIgnoreCase))
            {
                ITransitionInstanceManager.InvalidateOpinionTracksByFromActivityInstance(
                    kit, processId, restored.MainActInstanceId);
            }
        }
    }
}
