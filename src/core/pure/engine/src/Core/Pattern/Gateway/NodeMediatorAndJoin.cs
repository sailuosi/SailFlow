using System;
using sailflow.hosting;
using sailflow.utils;
using sailflow.data;
using mooSQL.data;
using sailflow.xml;
using sailflow.run;

namespace sailflow.run{
    /// <summary>
    /// 与合并节点处理类
    /// </summary>
    internal class NodeMediatorAndJoin : NodeMediatorGateway, ICompleteGatewayAutomaticlly
    {
        internal NodeMediatorAndJoin(Activity activity, IProcessModel processModel, SQLBuilder kit, SailClient client)
            : base(activity, processModel, kit, client)
        {

        }

        /// <summary>
        /// 计算汇合Token数目
        /// </summary>
        internal int GetTokensRequired()
        {
            int tokensRequired = this.ProcessModel.GetBackwardTransitionListCount(GatewayActivity.ActivityId);
            return tokensRequired;
        }

        /// <summary>
        /// 自动完成
        /// </summary>
        public NodeAutoExecutedResult CompleteAutomaticlly(ProcessInstanceEntity processInstance,
            string transitionId,
            Activity fromActivity,
            ActivityInstanceEntity fromActivityInstance,
            FlowCommandContext context,
            SQLBuilder kit)
        {
            int tokensRequired;
            int tokensHad;

            var existing = base.IActivityInstanceManager.GetActivityJoinPending(
                kit, processInstance.ProcessInstanceId, base.GatewayActivity.ActivityId);

            if (existing == null)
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
                var joinNode = base.IActivityInstanceManager.GetOrCreateJoinPending(
                    kit,
                    processInstance.ProcessInstanceId,
                    base.GatewayActivity.ActivityId,
                    () =>
                    {
                        var joinActivityInstance = base.CreateActivityInstanceObject(
                            base.GatewayActivity, processInstance, context);
                        joinActivityInstance.TokensRequired = GetTokensRequired();
                        joinActivityInstance.TokensHad = 1;
                        joinActivityInstance.ActivityState = (short)ActivityStateEnum.Running;
                        joinActivityInstance.GateWayTypeId = (short)GatewayDirectionEnum.AndJoin;
                        joinActivityInstance.NextStepPerformers = NextStepUtility.SerializeNextStepPerformers(
                            context.NextActivityPerformers, Sail.JsonSerializer);
                        base.InsertActivityInstance(joinActivityInstance, kit);
                        createdRef = joinActivityInstance;
                        return joinActivityInstance;
                    },
                    context);

                base.GatewayActivityInstance = joinNode;
                tokensRequired = joinNode.TokensRequired ?? GetTokensRequired();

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
                base.GatewayActivityInstance = existing;
                tokensRequired = base.GatewayActivityInstance.TokensRequired.Value;
                tokensHad = base.GatewayActivityInstance.TokensHad.Value;

                base.IActivityInstanceManager.IncreaseTokensHad(kit, base.GatewayActivityInstance.ActivityInstanceId, context);
                tokensHad = tokensHad + 1;
                if (base.GatewayActivityInstance.TokensHad != null)
                    base.GatewayActivityInstance.TokensHad = tokensHad;

                base.InsertTransitionInstance(processInstance,
                    transitionId,
                    fromActivityInstance,
                    existing,
                    TransitionTypeEnum.Forward,
                    TransitionFlyingTypeEnum.NotFlying,
                    context,
                    kit);
            }

            var decided = JoinTokenGatewayHelper.DecideAfterToken(
                Sail,
                base.GatewayActivity,
                base.GatewayActivityInstance,
                GatewayDirectionEnum.AndJoin,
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
