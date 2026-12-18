using System;
using sailflow.hosting;
using sailflow.data;
using mooSQL.data;
using sailflow.utils;
using sailflow.xml;
using sailflow.run;

namespace sailflow.run{
    /// <summary>
    /// XOrJoin：单例汇聚 AI（GetOrCreateJoinPending）；首座 Depart 下游，后来者 FallBehind。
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
            // 已有 Completed：后来者不得再建（XOr 单例；Reenter 亦按 FallBehind；Reject 仍拒绝）
            if (JoinLateArrivalGate.HasCompletedJoin(
                    base.IActivityInstanceManager,
                    kit,
                    processInstance.ProcessInstanceId,
                    base.GatewayActivity.ActivityId))
            {
                var late = JoinLateArrivalGate.ResolveAction(
                    base.GatewayActivity.JoinLeaveParams, hasCompletedJoin: true);
                if (late == JoinLateArrivalGate.LateArrivalAction.Reject)
                {
                    return JoinLateArrivalGate.ApplyAction(
                        late,
                        () => MarkFallBehindBranch(kit, fromActivityInstance));
                }

                return FallBehind(kit, fromActivityInstance);
            }

            var existing = base.IActivityInstanceManager.GetActivityJoinPending(
                kit, processInstance.ProcessInstanceId, base.GatewayActivity.ActivityId);
            if (existing != null)
            {
                // 首座已占 Pending（可能尚未 Complete）——后来者 FallBehind，禁止再加 Token / 再 Depart
                return FallBehind(kit, fromActivityInstance);
            }

            ActivityInstanceEntity createdRef = null;
            var joinNode = base.IActivityInstanceManager.GetOrCreateJoinPending(
                kit,
                processInstance.ProcessInstanceId,
                base.GatewayActivity.ActivityId,
                () =>
                {
                    var gatewayActivityInstance = base.CreateActivityInstanceObject(
                        base.GatewayActivity, processInstance, context);
                    gatewayActivityInstance.GateWayTypeId = (short)GatewayDirectionEnum.XOrJoin;
                    gatewayActivityInstance.TokensHad = 1;
                    gatewayActivityInstance.TokensRequired = 1;
                    gatewayActivityInstance.ActivityState = (short)ActivityStateEnum.Running;
                    gatewayActivityInstance.NextStepPerformers = NextStepUtility.SerializeNextStepPerformers(
                        context.NextActivityPerformers, Sail.JsonSerializer);
                    base.InsertActivityInstance(gatewayActivityInstance, kit);
                    createdRef = gatewayActivityInstance;
                    return gatewayActivityInstance;
                },
                context);

            var weOwnFirstSeat = createdRef != null
                && string.Equals(
                    joinNode.ActivityInstanceId,
                    createdRef.ActivityInstanceId,
                    StringComparison.OrdinalIgnoreCase);
            if (!weOwnFirstSeat)
            {
                // 竞态输给另一支：对方已是单例赢家
                return FallBehind(kit, fromActivityInstance);
            }

            base.GatewayActivityInstance = joinNode;

            base.InsertTransitionInstance(processInstance,
                transitionId,
                fromActivityInstance,
                joinNode,
                TransitionTypeEnum.Forward,
                TransitionFlyingTypeEnum.NotFlying,
                context,
                kit);

            var decided = JoinTokenGatewayHelper.DecideAfterToken(
                Sail,
                base.GatewayActivity,
                joinNode,
                GatewayDirectionEnum.XOrJoin,
                arrivedCount: 1,
                denominator: 1,
                processInstance,
                transitionId,
                kit);

            return JoinTokenGatewayHelper.ApplyDecision(
                this, decided, context, kit, NodeAutoExecutedStatus.Successed);
        }

        NodeAutoExecutedResult FallBehind(SQLBuilder kit, ActivityInstanceEntity fromActivityInstance)
        {
            MarkFallBehindBranch(kit, fromActivityInstance);
            return NodeAutoExecutedResult.CreateGatewayExecutedResult(
                NodeAutoExecutedStatus.FallBehindOfXOrJoin);
        }

        void MarkFallBehindBranch(SQLBuilder kit, ActivityInstanceEntity fromActivityInstance)
        {
            if (fromActivityInstance == null
                || string.IsNullOrWhiteSpace(fromActivityInstance.ActivityInstanceId))
                return;

            fromActivityInstance.CanNotRenewInstance = 1;
            base.IActivityInstanceManager.Update(kit, new ActivityInstanceEntity
            {
                ActivityInstanceId = fromActivityInstance.ActivityInstanceId,
                CanNotRenewInstance = (byte)1
            });
        }
    }
}
