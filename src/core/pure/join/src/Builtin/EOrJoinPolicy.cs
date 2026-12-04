namespace sailflow.join.Builtin;

/// <summary>
/// 增强或合并：分母由 mediator 按 Count/Forced 算好；缺省 cancelRemaining=true（对齐原 EOrJoin 完成时阻断余支）。
/// 禁止 sealed。
/// </summary>
public class EOrJoinPolicy : IJoinPolicy
{
    public virtual string Type => JoinPolicyTypeCodes.EOr;

    public virtual JoinJudgeResult Evaluate(JoinPolicyContext ctx) =>
        ThresholdJoinHelper.Evaluate(ctx, defaultCancelRemaining: true);
}
