using System;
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
            if (gatewayNode == null || string.IsNullOrWhiteSpace(gatewayNode.ActivityId))
                throw new WfXpdlException(
                    "AndJoinMI split gateway not found in process model. ReasonCode=JoinSplitActivityMissing");

            var gatewayActivityInstance = base.IActivityInstanceManager.GetActivityInstanceLatest(
                Kit, processInstanceId, gatewayNode.ActivityId);
            if (gatewayActivityInstance == null
                || string.IsNullOrWhiteSpace(gatewayActivityInstance.ActivityInstanceId))
                throw new WfRuntimeException(
                    "AndJoinMI split activity instance not found. ReasonCode=JoinSplitInstanceMissing");

            var splitedActivityInstanceList = base.IActivityInstanceManager.GetValidSplitedActivityInstanceList(
                Kit, processInstanceId, gatewayActivityInstance.ActivityInstanceId);
            return splitedActivityInstanceList?.Count ?? 0;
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

                ActivityInstanceEntity createdRef = null;
                joinNode = base.IActivityInstanceManager.GetOrCreateJoinPending(
                    kit,
                    processInstance.ProcessInstanceId,
                    base.GatewayActivity.ActivityId,
                    () =>
                    {
                        var joinActivityInstance = base.CreateActivityInstanceObject(base.GatewayActivity,
                            processInstance, context);
                        joinActivityInstance.TokensRequired = GetTokensRequired(
                            processInstance.BizPK, processInstance.ProcessInstanceId, base.GatewayActivity);
                        joinActivityInstance.TokensHad = 1;
                        joinActivityInstance.ActivityState = (short)ActivityStateEnum.Running;
                        joinActivityInstance.GateWayTypeId = (short)GatewayDirectionEnum.AndJoinMI;
                        joinActivityInstance.NextStepPerformers = NextStepUtility.SerializeNextStepPerformers(
                            context.NextActivityPerformers, Sail.JsonSerializer);
                        base.InsertActivityInstance(joinActivityInstance, kit);
                        createdRef = joinActivityInstance;
                        return joinActivityInstance;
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
                    tokensHad = base.IActivityInstanceManager.IncreaseTokensHad(
                        kit, joinNode.ActivityInstanceId, context);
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
                base.GatewayActivityInstance = joinNode;
                tokensRequired = base.GatewayActivityInstance.TokensRequired.Value;
                tokensHad = base.GatewayActivityInstance.TokensHad.Value;

                tokensHad = base.IActivityInstanceManager.IncreaseTokensHad(
                    kit, base.GatewayActivityInstance.ActivityInstanceId, context);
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
