using System;
using System.Collections.Generic;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.join;
using sailflow.utils;
using sailflow.xml;

namespace sailflow.run;

/// <summary>
/// 汇聚 token 累加后的管道判定（And/Or/XOr/AndJoinMI 共用）。
/// 须已挂 <see cref="IJoinPolicyPipeline"/>；未挂由 <see cref="SailClient.GetJoinPolicyPipelineRequired"/> 抛异常。
/// </summary>
internal static class JoinTokenGatewayHelper
{
    /// <summary>
    /// 问 Activate 再问 Depart。
    /// Depart = 应 Complete；Activate = 仅 Activated；Waiting = 保持 Running/Activated。
    /// </summary>
    internal static JoinJudgeResult DecideAfterToken(
        SailClient sail,
        Activity joinActivity,
        ActivityInstanceEntity joinAi,
        GatewayDirectionEnum direction,
        int arrivedCount,
        int denominator,
        ProcessInstanceEntity processInstance,
        string transitionId,
        SQLBuilder kit)
    {
        var pipeline = (sail ?? throw new ArgumentNullException(nameof(sail)))
            .GetJoinPolicyPipelineRequired();
        if (processInstance == null)
            throw new ArgumentNullException(nameof(processInstance));
        if (joinAi == null)
            throw new ArgumentNullException(nameof(joinAi));

        var activateType = joinActivity?.JoinActivateType;
        var activateParams = joinActivity?.JoinActivateParams;
        var leaveType = joinActivity?.JoinLeaveType;
        var leaveParams = joinActivity?.JoinLeaveParams;

        var defaultType = JoinPolicyDefaults.InferType(direction);
        var arrivedTransitionIds = ResolveArrivedTransitionIds(
            sail, processInstance, joinAi.ActivityInstanceId, transitionId, kit);

        var activateReq = new JoinInvokeRequest
        {
            ProcessInstanceId = processInstance.ProcessInstanceId,
            JoinActivity = joinActivity,
            JoinActivityInstance = joinAi,
            ArrivedCount = arrivedCount,
            Denominator = denominator,
            GatewayDirection = direction,
            Phase = JoinPhase.Activate,
            PolicyType = string.IsNullOrWhiteSpace(activateType) ? defaultType : activateType,
            PolicyParamsJson = activateParams,
            CurrentTransitionId = transitionId,
            ArrivedTransitionIds = arrivedTransitionIds
        };

        if (!pipeline.TryEvaluate(activateReq, out var activateResult) || activateResult == null)
            throw new InvalidOperationException(
                "IJoinPolicyPipeline.TryEvaluate returned false for Activate. Check UseJoinPolicies registration.");

        if (activateResult.IsReject)
            return activateResult;

        if (activateResult.IsWaiting)
            return JoinJudgeResult.Waiting(activateResult.ReasonCode, activateResult.Message);

        var departReq = new JoinInvokeRequest
        {
            ProcessInstanceId = processInstance.ProcessInstanceId,
            JoinActivity = joinActivity,
            JoinActivityInstance = joinAi,
            ArrivedCount = arrivedCount,
            Denominator = denominator,
            GatewayDirection = direction,
            Phase = JoinPhase.Depart,
            PolicyType = string.IsNullOrWhiteSpace(leaveType) ? defaultType : leaveType,
            PolicyParamsJson = leaveParams,
            CurrentTransitionId = transitionId,
            ArrivedTransitionIds = arrivedTransitionIds
        };

        if (!pipeline.TryEvaluate(departReq, out var departResult) || departResult == null)
            throw new InvalidOperationException(
                "IJoinPolicyPipeline.TryEvaluate returned false for Depart. Check UseJoinPolicies registration.");

        if (departResult.IsReject)
            return departResult;

        if (departResult.IsDepart)
            return departResult;

        // Activate 已过、Depart 未过（Waiting 或误返 Activate）
        var onlyActivate = JoinJudgeResult.Activate(
            activateResult.ReasonCode ?? "ActivateOnly",
            activateResult.Message ?? "Activated; waiting depart threshold.");
        onlyActivate.CancelRemainingBranches = activateResult.CancelRemainingBranches
                                               || departResult.CancelRemainingBranches;
        return onlyActivate;
    }

    /// <summary>按管道结果更新汇聚 AI 状态并映射网关执行结果。</summary>
    internal static NodeAutoExecutedResult ApplyDecision(
        NodeMediatorGateway mediator,
        JoinJudgeResult decision,
        FlowCommandContext context,
        SQLBuilder kit,
        NodeAutoExecutedStatus waitingStatus)
    {
        if (decision == null)
            throw new ArgumentNullException(nameof(decision));

        if (decision.IsReject)
        {
            var reason = string.IsNullOrWhiteSpace(decision.ReasonCode)
                ? JoinLateArrivalGate.ReasonJoinAlreadyLeft
                : decision.ReasonCode.Trim();
            var failed = NodeAutoExecutedResult.CreateGatewayExecutedResult(NodeAutoExecutedStatus.Failed);
            var detail = string.IsNullOrWhiteSpace(decision.Message)
                ? "Join policy rejected."
                : decision.Message.Trim();
            failed.Message = detail + " ReasonCode=" + reason;
            return failed;
        }

        if (decision.IsDepart)
        {
            mediator.CompleteActivityInstance(
                mediator.GatewayActivityInstance.ActivityInstanceId, context, kit);
            mediator.GatewayActivityInstance.ActivityState = (short)ActivityStateEnum.Completed;
            MaybeCancelRemaining(mediator, decision, kit);
            return NodeAutoExecutedResult.CreateGatewayExecutedResult(NodeAutoExecutedStatus.Successed);
        }

        if (decision.IsActivate)
        {
            mediator.IActivityInstanceManager.SetActivated(
                kit,
                mediator.GatewayActivityInstance.ActivityInstanceId,
                context);
            mediator.GatewayActivityInstance.ActivityState = (short)ActivityStateEnum.Activated;
            MaybeCancelRemaining(mediator, decision, kit);
            return NodeAutoExecutedResult.CreateGatewayExecutedResult(waitingStatus);
        }

        // Waiting：AndJoin 历史恒 Successed；OrJoin/EOr 用 WaitingForOthersJoin
        return NodeAutoExecutedResult.CreateGatewayExecutedResult(waitingStatus);
    }

    /// <summary>
    /// 从 Track 汇总指向本汇聚 AI 的转移 Id；保证含本次 transitionId（插入后查询仍漏时兜底）。
    /// </summary>
    static IReadOnlyList<string> ResolveArrivedTransitionIds(
        SailClient sail,
        ProcessInstanceEntity processInstance,
        string joinActivityInstanceId,
        string currentTransitionId,
        SQLBuilder kit)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var tracks = sail.ManagerFactory.Transitions.GetTransitionInstanceListByProcessInstance(
            kit,
            processInstance.BizPK,
            processInstance.ProcessId,
            processInstance.ProcessInstanceId);
        if (tracks != null)
        {
            foreach (var t in tracks)
            {
                if (t == null || !TrackKinds.IsGraphTrack(t) || string.IsNullOrWhiteSpace(t.TransitionId))
                    continue;
                if (!string.Equals(t.ToActInstanceId, joinActivityInstanceId, StringComparison.OrdinalIgnoreCase))
                    continue;
                set.Add(t.TransitionId.Trim());
            }
        }

        if (!string.IsNullOrWhiteSpace(currentTransitionId))
            set.Add(currentTransitionId.Trim());

        return set.ToList();
    }

    static void MaybeCancelRemaining(
        NodeMediatorGateway mediator,
        JoinJudgeResult decision,
        SQLBuilder kit)
    {
        if (!decision.CancelRemainingBranches)
            return;
        mediator.IActivityInstanceManager.UpdateActivityInstanceBlockedBetweenSplitJoin(
            kit,
            mediator.GatewayActivity,
            mediator.GatewayActivityInstance,
            mediator.ProcessModel);
    }
}
