using System;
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
        string processInstanceId)
    {
        var pipeline = (sail ?? throw new ArgumentNullException(nameof(sail)))
            .GetJoinPolicyPipelineRequired();

        var activateType = joinActivity?.JoinActivateType;
        var activateParams = joinActivity?.JoinActivateParams;
        var leaveType = joinActivity?.JoinLeaveType;
        var leaveParams = joinActivity?.JoinLeaveParams;

        var defaultType = JoinPolicyDefaults.InferType(direction);

        var activateReq = new JoinInvokeRequest
        {
            ProcessInstanceId = processInstanceId,
            JoinActivity = joinActivity,
            JoinActivityInstance = joinAi,
            ArrivedCount = arrivedCount,
            Denominator = denominator,
            GatewayDirection = direction,
            Phase = JoinPhase.Activate,
            PolicyType = string.IsNullOrWhiteSpace(activateType) ? defaultType : activateType,
            PolicyParamsJson = activateParams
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
            ProcessInstanceId = processInstanceId,
            JoinActivity = joinActivity,
            JoinActivityInstance = joinAi,
            ArrivedCount = arrivedCount,
            Denominator = denominator,
            GatewayDirection = direction,
            Phase = JoinPhase.Depart,
            PolicyType = string.IsNullOrWhiteSpace(leaveType) ? defaultType : leaveType,
            PolicyParamsJson = leaveParams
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
            return NodeAutoExecutedResult.CreateGatewayExecutedResult(NodeAutoExecutedStatus.Failed);

        if (decision.IsDepart)
        {
            mediator.CompleteActivityInstance(
                mediator.GatewayActivityInstance.ActivityInstanceId, context, kit);
            mediator.GatewayActivityInstance.ActivityState = (short)ActivityStateEnum.Completed;
            return NodeAutoExecutedResult.CreateGatewayExecutedResult(NodeAutoExecutedStatus.Successed);
        }

        if (decision.IsActivate)
        {
            mediator.IActivityInstanceManager.SetActivated(
                kit.useSQL(),
                mediator.GatewayActivityInstance.ActivityInstanceId,
                context);
            mediator.GatewayActivityInstance.ActivityState = (short)ActivityStateEnum.Activated;
            return NodeAutoExecutedResult.CreateGatewayExecutedResult(waitingStatus);
        }

        // Waiting：AndJoin 历史恒 Successed；OrJoin 用 WaitingForOthersJoin
        return NodeAutoExecutedResult.CreateGatewayExecutedResult(waitingStatus);
    }
}
