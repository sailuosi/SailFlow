using sailflow.hosting;
using sailflow.utils;
using sailflow.data;
using mooSQL.data;
using sailflow.xml;
using sailflow.run;

namespace sailflow.run{
    /// <summary>
    /// AndJoinMI 节点处理类
    /// </summary>
    internal class NodeMediatorAndJoinMI : NodeMediatorGateway, ICompleteGatewayAutomaticlly
    {
        internal NodeMediatorAndJoinMI(Activity activity, IProcessModel processModel, SQLBuilder kit, SailClient client)
            : base(activity, processModel, kit, client)
        {

        }

        internal int GetTokensRequired(string bizPK, string processInstanceId, Activity joinNode)
        {
            int joinCount = 0, splitCount = 0;
            var gatewayNode = base.ProcessModel.GetBackwardGatewayActivity(joinNode, ref joinCount, ref splitCount);

            var gatewayActivityInstance = base.IActivityInstanceManager.GetActivityInstanceLatest(Kit.useSQL(), processInstanceId, gatewayNode.ActivityId);
            var splitedActivityInstanceList = base.IActivityInstanceManager.GetValidSplitedActivityInstanceList(Kit.useSQL(), processInstanceId, gatewayActivityInstance.ActivityInstanceId);
            int tokensCount = splitedActivityInstanceList.Count;

            return tokensCount;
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

            int tokensRequired = 0;
            int tokensHad = 0;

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

                var joinActivityInstance = base.CreateActivityInstanceObject(base.GatewayActivity,
                    processInstance, context);

                joinActivityInstance.TokensRequired = GetTokensRequired(processInstance.BizPK, processInstance.ProcessInstanceId, base.GatewayActivity);
                joinActivityInstance.TokensHad = 1;
                tokensRequired = joinActivityInstance.TokensRequired.Value;
                tokensHad = 1;

                joinActivityInstance.ActivityState = (short)ActivityStateEnum.Running;
                joinActivityInstance.GateWayTypeId = (short)GatewayDirectionEnum.AndJoinMI;

                joinActivityInstance.NextStepPerformers = NextStepUtility.SerializeNextStepPerformers(context.NextActivityPerformers, Sail.JsonSerializer);

                base.InsertActivityInstance(joinActivityInstance, kit);
                base.InsertTransitionInstance(processInstance,
                    transitionId,
                    fromActivityInstance,
                    joinActivityInstance,
                    TransitionTypeEnum.Forward,
                    TransitionFlyingTypeEnum.NotFlying,
                    context,
                    kit);
            }
            else
            {
                base.GatewayActivityInstance = joinNode;
                tokensRequired = base.GatewayActivityInstance.TokensRequired.Value;
                tokensHad = base.GatewayActivityInstance.TokensHad.Value;

                base.IActivityInstanceManager.IncreaseTokensHad(kit.useSQL(), base.GatewayActivityInstance.ActivityInstanceId, context);
                tokensHad = tokensHad + 1;
                if (base.GatewayActivityInstance.TokensHad != null)
                    base.GatewayActivityInstance.TokensHad = tokensHad;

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
                GatewayDirectionEnum.AndJoinMI,
                tokensHad,
                tokensRequired,
                processInstance,
                transitionId,
                kit);

            return JoinTokenGatewayHelper.ApplyDecision(
                this, decided, context, kit, NodeAutoExecutedStatus.Successed);
        }
    }
}
