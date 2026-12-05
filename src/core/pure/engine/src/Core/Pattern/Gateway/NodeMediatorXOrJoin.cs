using sailflow.hosting;
using sailflow.data;
using mooSQL.data;
using sailflow.utils;
using sailflow.xml;
using sailflow.run;

namespace sailflow.run{
    /// <summary>
    /// XOrJoin 节点处理类
    /// </summary>
    internal class NodeMediatorXOrJoin : NodeMediatorGateway, ICompleteGatewayAutomaticlly
    {
        internal NodeMediatorXOrJoin(Activity activity, IProcessModel processModel, SQLBuilder kit, SailClient client)
            : base(activity, processModel, kit, client)
        {

        }

        public NodeAutoExecutedResult CompleteAutomaticlly(ProcessInstanceEntity processInstance,
            string transitionId,
            Activity fromActivity,
            ActivityInstanceEntity fromActivityInstance,
            FlowCommandContext context,
            SQLBuilder kit)
        {
            var blocked = JoinLateArrivalGate.TryBlockCreate(
                base.GatewayActivity,
                base.IActivityInstanceManager,
                kit,
                processInstance.ProcessInstanceId,
                fromActivityInstance);
            if (blocked != null)
                return blocked;

            var gatewayActivityInstance = base.CreateActivityInstanceObject(base.GatewayActivity,
                processInstance, context);

            gatewayActivityInstance.GateWayTypeId = (short)GatewayDirectionEnum.XOrJoin;
            gatewayActivityInstance.TokensHad = 1;
            gatewayActivityInstance.TokensRequired = 1;
            gatewayActivityInstance.ActivityState = (short)ActivityStateEnum.Running;

            base.InsertActivityInstance(gatewayActivityInstance, kit);
            base.GatewayActivityInstance = gatewayActivityInstance;

            base.InsertTransitionInstance(processInstance,
                transitionId,
                fromActivityInstance,
                gatewayActivityInstance,
                TransitionTypeEnum.Forward,
                TransitionFlyingTypeEnum.NotFlying,
                context,
                kit);

            var decided = JoinTokenGatewayHelper.DecideAfterToken(
                Sail,
                base.GatewayActivity,
                gatewayActivityInstance,
                GatewayDirectionEnum.XOrJoin,
                arrivedCount: 1,
                denominator: 1,
                processInstance,
                transitionId,
                kit);

            return JoinTokenGatewayHelper.ApplyDecision(
                this, decided, context, kit, NodeAutoExecutedStatus.Successed);
        }
    }
}
