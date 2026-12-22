using sailflow.utils;
using sailflow.events;

namespace sailflow.biz.Approval;

/// <summary>
/// Q8：引擎终态信号 → OnFinish / OnAborted / OnReversed。
/// 有 <see cref="ProcessStateEnum"/> 时以状态为「是否到 End」校正；事件补 Outcome / AbortKind。
/// 到 End 的办结只认 <see cref="EventFireTypeEnum.OnProcessCompleted"/>（驳回到 End 另认 Rejected），避免 Close / Jump / Resend 成功事件再 Finish 一次。
/// </summary>
public static class SailApprovalLifecycleMapper
{
    /// <summary>
    /// 映射终态回调。SendBack / 运行中驳回落点 / 步骤撤回等非终态返回 <see cref="SailApprovalLifecycleKind.None"/>。
    /// </summary>
    public static SailApprovalLifecycleDecision Map(
        EventFireTypeEnum? eventType,
        ProcessStateEnum? processState = null)
    {
        if (processState.HasValue)
        {
            switch (processState.Value)
            {
                case ProcessStateEnum.Completed:
                    // Close / Jump / Resend 到 End 会再发 OnProcessCompleted；成功事件本身不再 Finish。
                    if (eventType is EventFireTypeEnum.OnProcessClosed
                        or EventFireTypeEnum.OnProcessJumped
                        or EventFireTypeEnum.OnProcessResent)
                        return SailApprovalLifecycleDecision.Ignore;
                    return SailApprovalLifecycleDecision.Finish(
                        eventType == EventFireTypeEnum.OnProcessRejected
                            ? ApprovalOutcomeCodes.Rejected
                            : ApprovalOutcomeCodes.Approved);

                case ProcessStateEnum.Canceled:
                    return SailApprovalLifecycleDecision.Abort(ApprovalAbortKind.Cancel);

                case ProcessStateEnum.Discarded:
                    return SailApprovalLifecycleDecision.Abort(ApprovalAbortKind.Discard);

                case ProcessStateEnum.Terminated:
                    return SailApprovalLifecycleDecision.Abort(ApprovalAbortKind.Terminate);

                case ProcessStateEnum.Running:
                case ProcessStateEnum.Ready:
                case ProcessStateEnum.Suspended:
                case ProcessStateEnum.NotStart:
                    if (eventType is EventFireTypeEnum.OnProcessReversed)
                        return SailApprovalLifecycleDecision.Reversed;
                    // 非终态：仅当事件本身是明确的「未到 End 终局」且无状态冲突时才 Abort；
                    // OnProcessRejected / OnProcessWithdrawn 在 Running 下不是单据终态。
                    if (eventType is EventFireTypeEnum.OnProcessClosed)
                        return SailApprovalLifecycleDecision.Abort(ApprovalAbortKind.Close);
                    if (eventType is EventFireTypeEnum.OnProcessCanceled)
                        return SailApprovalLifecycleDecision.Abort(ApprovalAbortKind.Cancel);
                    if (eventType is EventFireTypeEnum.OnProcessDiscarded)
                        return SailApprovalLifecycleDecision.Abort(ApprovalAbortKind.Discard);
                    if (eventType is EventFireTypeEnum.OnProcessTerminated)
                        return SailApprovalLifecycleDecision.Abort(ApprovalAbortKind.Terminate);
                    return SailApprovalLifecycleDecision.Ignore;
            }
        }

        // 读不到 ProcessState 时不当终态回写
        return SailApprovalLifecycleDecision.Ignore;
    }
}
