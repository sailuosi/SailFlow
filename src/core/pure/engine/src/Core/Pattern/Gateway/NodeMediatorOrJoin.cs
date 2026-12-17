using System;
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
            ActivityInstanceEntity splitActivityInstance = base.IActivityInstanceManager.GetActivityInstanceLatest(kit, processInstanceId, splitActivity.ActivityId);

            return base.IActivityInstanceManager.GetGatewayInstanceCountByTransition(kit, splitActivity.ActivityId, splitActivityInstance.ActivityInstanceId, processInstanceId);
        }

        public NodeAutoExecutedResult CompleteAutomaticlly(ProcessInstanceEntity processInstance,
            string transitionId,
            Activity fromActivity,
            ActivityInstanceEntity fromActivityInstance,
            FlowCommandContext context,
            SQLBuilder kit)
        {
            ActivityInstanceEntity joinNode = base.IActivityInstanceManager.GetActivityJoinPending(
                kit, processInstance.ProcessInstanceId, base.GatewayActivity.ActivityId);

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

                ActivityInstanceEntity createdRef = null;
                joinNode = base.IActivityInstanceManager.GetOrCreateJoinPending(
                    kit,
                    processInstance.ProcessInstanceId,
                    base.GatewayActivity.ActivityId,
                    () =>
                    {
                        var created = base.CreateActivityInstanceObject(base.GatewayActivity,
                            processInstance, context);
                        created.TokensRequired = GetTokensRequired(processInstance.ProcessInstanceId, base.GatewayActivity, kit);
                        created.TokensHad = 1;
                        created.ActivityState = (short)ActivityStateEnum.Running;
                        created.GateWayTypeId = (short)GatewayDirectionEnum.OrJoin;
                        created.NextStepPerformers = NextStepUtility.SerializeNextStepPerformers(
                            context.NextActivityPerformers, Sail.JsonSerializer);
                        base.InsertActivityInstance(created, kit);
                        createdRef = created;
                        return created;
                    },
                    context);

                base.GatewayActivityInstance = joinNode;
                tokensRequired = joinNode.TokensRequired ?? 0;

                var weOwnFirstSeat = createdRef != null
                    && string.Equals(
                        joinNode.ActivityInstanceId,
                        createdRef.ActivityInstanceId,
                        StringComparison.OrdinalIgnoreCase);
                if (weOwnFirstSeat)
                {
                    tokensHad = joinNode.TokensHad ?? 1;
                }
                else
                {
                    tokensHad = joinNode.TokensHad ?? 0;
                    base.IActivityInstanceManager.IncreaseTokensHad(
                        kit, joinNode.ActivityInstanceId, context);
                    tokensHad = tokensHad + 1;
                    joinNode.TokensHad = tokensHad;
                }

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

                base.IActivityInstanceManager.IncreaseTokensHad(kit, base.GatewayActivityInstance.ActivityInstanceId, context);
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
