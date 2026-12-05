using sailflow.hosting;
using sailflow.utils;
using sailflow.data;
using mooSQL.data;
using sailflow.xml;
using sailflow.run;

namespace sailflow.run{
    /// <summary>
    /// OrJoin 节点处理类
    /// </summary>
    internal class NodeMediatorOrJoin : NodeMediatorGateway, ICompleteGatewayAutomaticlly
    {
        internal NodeMediatorOrJoin(Activity activity, IProcessModel processModel, SQLBuilder kit, SailClient client)
            : base(activity, processModel, kit, client)
        {

        }

        internal int GetTokensRequired(string processInstanceId,
            Activity gatewayActivity,
            SQLBuilder kit)
        {
            int splitCount = 0;
            int joinCount = 0;
            Activity splitActivity = this.ProcessModel.GetBackwardGatewayActivity(gatewayActivity, ref joinCount, ref splitCount);
            ActivityInstanceEntity splitActivityInstance = base.IActivityInstanceManager.GetActivityInstanceLatest(kit.useSQL(), processInstanceId, splitActivity.ActivityId);

            return base.IActivityInstanceManager.GetGatewayInstanceCountByTransition(kit.useSQL(), splitActivity.ActivityId, splitActivityInstance.ActivityInstanceId, processInstanceId);
        }

        public NodeAutoExecutedResult CompleteAutomaticlly(ProcessInstanceEntity processInstance,
            string transitionId,
            Activity fromActivity,
            ActivityInstanceEntity fromActivityInstance,
            FlowCommandContext context,
            SQLBuilder kit)
        {
            ActivityInstanceEntity joinNode = base.IActivityInstanceManager.GetActivityJoinPending(
                kit.useSQL(), processInstance.ProcessInstanceId, base.GatewayActivity.ActivityId);

            int tokensHad;
            int tokensRequired;

            if (joinNode == null)
            {
                var blocked = JoinLateArrivalGate.TryBlockCreate(
                    base.GatewayActivity,
                    base.IActivityInstanceManager,
                    kit,
                    processInstance.ProcessInstanceId,
                    fromActivityInstance);
                if (blocked != null)
                    return blocked;

                joinNode = base.CreateActivityInstanceObject(base.GatewayActivity,
                    processInstance, context);

                joinNode.TokensRequired = GetTokensRequired(processInstance.ProcessInstanceId, base.GatewayActivity, kit);
                joinNode.TokensHad = 1;
                tokensHad = 1;
                tokensRequired = joinNode.TokensRequired.Value;

                joinNode.ActivityState = (short)ActivityStateEnum.Running;
                joinNode.GateWayTypeId = (short)GatewayDirectionEnum.OrJoin;

                joinNode.NextStepPerformers = NextStepUtility.SerializeNextStepPerformers(context.NextActivityPerformers, Sail.JsonSerializer);

                base.InsertActivityInstance(joinNode, kit);
                base.InsertTransitionInstance(processInstance,
                    transitionId,
                    fromActivityInstance,
                    joinNode,
                    TransitionTypeEnum.Forward,
                    TransitionFlyingTypeEnum.NotFlying,
                    context,
                    kit);
            }
            else
            {
                tokensHad = (joinNode.TokensHad ?? 0) + 1;
                tokensRequired = joinNode.TokensRequired ?? 0;
                joinNode.TokensHad = tokensHad;
                base.GatewayActivityInstance = joinNode;

                base.IActivityInstanceManager.IncreaseTokensHad(kit.useSQL(), base.GatewayActivityInstance.ActivityInstanceId, context);
                base.InsertTransitionInstance(processInstance,
                    transitionId,
                    fromActivityInstance,
                    joinNode,
                    TransitionTypeEnum.Forward,
                    TransitionFlyingTypeEnum.NotFlying,
                    context,
                    kit);
            }

            var decided = JoinTokenGatewayHelper.DecideAfterToken(
                Sail,
                base.GatewayActivity,
                base.GatewayActivityInstance,
                GatewayDirectionEnum.OrJoin,
                tokensHad,
                tokensRequired,
                processInstance,
                transitionId,
                kit);

            return JoinTokenGatewayHelper.ApplyDecision(
                this, decided, context, kit, NodeAutoExecutedStatus.WaitingForOthersJoin);
        }
    }
}
