using System;
using sailflow.hosting;
using sailflow.utils;
using sailflow.data;
using mooSQL.data;
using sailflow.xml;
using sailflow.run;

namespace sailflow.run{
    /// <summary>
    /// AndJoin（并行汇聚）：分母固定为图上入边条数；未齐保持 Running。
    /// 条件/包容「按实发支」请用 OrJoin，勿与本类混淆（见 doc/sail/theme/专题-并行汇聚.md §2.1）。
    /// </summary>
    internal class NodeMediatorAndJoin : NodeMediatorGateway, ICompleteGatewayAutomaticlly
    {
        internal NodeMediatorAndJoin(Activity activity, IProcessModel processModel, SQLBuilder kit, SailClient client)
            : base(activity, processModel, kit, client)
        {

        }

        /// <summary>
        /// TokensRequired = 图入度（<see cref="IProcessModel.GetBackwardTransitionListCount"/>），
        /// 非运行时实际走了几条。入边带条件却仍用 AndJoin 时，未走支永不交 token，可能永久等齐。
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
                base.GatewayActivityInstance = existing;
                tokensRequired = base.GatewayActivityInstance.TokensRequired.Value;
                tokensHad = base.GatewayActivityInstance.TokensHad.Value;

                tokensHad = base.IActivityInstanceManager.IncreaseTokensHad(
                    kit, base.GatewayActivityInstance.ActivityInstanceId, context);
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
