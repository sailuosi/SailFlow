using System;
using System.Collections.Generic;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.utils;
using sailflow.xml;
using sailflow.run;

namespace sailflow.run{
    /// <summary>
    /// EOrJoin：Count / Forced 算分母与是否计票；完成判定走 JoinPolicy（默认 Type=EOr，缺省阻断余支）。
    /// </summary>
    internal class NodeMediatorEOrJoin : NodeMediatorGateway, ICompleteGatewayAutomaticlly
    {
        internal NodeMediatorEOrJoin(Activity activity, IProcessModel processModel, SQLBuilder kit, SailClient client)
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
            var passType = GatewayActivity.GatewayDetail?.JoinPassType ?? GatewayJoinPassEnum.None;
            if (passType == GatewayJoinPassEnum.Count)
                return CompleteByCount(processInstance, transitionId, fromActivityInstance, context, kit);
            if (passType == GatewayJoinPassEnum.Forced)
                return CompleteByForced(processInstance, transitionId, fromActivityInstance, context, kit);

            var missing = NodeAutoExecutedResult.CreateGatewayExecutedResult(
                NodeAutoExecutedStatus.EOrJoinPassTypeRequired);
            missing.Message =
                "EOrJoin requires JoinPassType Count or Forced. ReasonCode=EOrJoinPassTypeRequired";
            return missing;
        }

        NodeAutoExecutedResult CompleteByCount(
            ProcessInstanceEntity processInstance,
            string transitionId,
            ActivityInstanceEntity fromActivityInstance,
            FlowCommandContext context,
            SQLBuilder kit)
        {
            if (context.ControlParameterSheet == null || context.ControlParameterSheet.EOrJoinTokenPassCount <= 0)
            {
                throw new WfXpdlException(
                    Sail.Messages.GetEngineMessage("nodemediatoreorjoin.CompleteAutomaticallyByTokensCount.error"));
            }

            var tokensRequired = context.ControlParameterSheet.EOrJoinTokenPassCount;
            return CompleteWithTokens(processInstance, transitionId, fromActivityInstance, tokensRequired, context, kit);
        }

        NodeAutoExecutedResult CompleteByForced(
            ProcessInstanceEntity processInstance,
            string transitionId,
            ActivityInstanceEntity fromActivityInstance,
            FlowCommandContext context,
            SQLBuilder kit)
        {
            IList<Transition> forcedTransitionList;
            var tokensRequired = ProcessModel.GetForcedBranchesCountBeforeEOrJoin(GatewayActivity, out forcedTransitionList);
            if (tokensRequired == 0)
            {
                throw new WfXpdlException(
                    Sail.Messages.GetEngineMessage("nodemediatoreorjoin.CompleteAutomaticallyByForcedBranchesCount.error"));
            }

            var forcedCount = forcedTransitionList.Count(t => t.TransitionId == transitionId);
            if (forcedCount == 0)
                return NodeAutoExecutedResult.CreateGatewayExecutedResult(NodeAutoExecutedStatus.NotForcedBrancheWhenEOrJoin);

            return CompleteWithTokens(processInstance, transitionId, fromActivityInstance, tokensRequired, context, kit);
        }

        NodeAutoExecutedResult CompleteWithTokens(
            ProcessInstanceEntity processInstance,
            string transitionId,
            ActivityInstanceEntity fromActivityInstance,
            int tokensRequired,
            FlowCommandContext context,
            SQLBuilder kit)
        {
            ActivityInstanceEntity joinNode = IActivityInstanceManager.GetActivityJoinPending(
                kit, processInstance.ProcessInstanceId, GatewayActivity.ActivityId);

            int tokensHad;

            if (joinNode == null)
            {
                var blocked = JoinLateArrivalGate.TryBlockCreate(
                    GatewayActivity,
                    IActivityInstanceManager,
                    kit,
                    processInstance.ProcessInstanceId,
                    fromActivityInstance);
                if (blocked != null)
                    return blocked;

                ActivityInstanceEntity createdRef = null;
                joinNode = IActivityInstanceManager.GetOrCreateJoinPending(
                    kit,
                    processInstance.ProcessInstanceId,
                    GatewayActivity.ActivityId,
                    () =>
                    {
                        var created = CreateActivityInstanceObject(GatewayActivity, processInstance, context);
                        created.TokensRequired = tokensRequired;
                        created.TokensHad = 1;
                        created.ActivityState = (short)ActivityStateEnum.Running;
                        created.GateWayTypeId = (short)GatewayDirectionEnum.EOrJoin;
                        created.NextStepPerformers = NextStepUtility.SerializeNextStepPerformers(
                            context.NextActivityPerformers, Sail.JsonSerializer);
                        InsertActivityInstance(created, kit);
                        createdRef = created;
                        return created;
                    },
                    context);

                GatewayActivityInstance = joinNode;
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
                    tokensHad = IActivityInstanceManager.IncreaseTokensHad(
                        kit, joinNode.ActivityInstanceId, context);
                    joinNode.TokensHad = tokensHad;
                }

                InsertTransitionInstance(processInstance,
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
                GatewayActivityInstance = joinNode;
                tokensHad = IActivityInstanceManager.IncreaseTokensHad(
                    kit, GatewayActivityInstance.ActivityInstanceId, context);
                joinNode.TokensHad = tokensHad;
                InsertTransitionInstance(processInstance,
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
                GatewayActivity,
                GatewayActivityInstance,
                GatewayDirectionEnum.EOrJoin,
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
