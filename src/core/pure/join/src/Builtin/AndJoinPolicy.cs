namespace sailflow.join.Builtin;

/// <summary>并行汇聚：分母=入边/TokensRequired；threshold 缺省全到齐。禁止 sealed。</summary>
public class AndJoinPolicy : IJoinPolicy
{
    public virtual string Type => JoinPolicyTypeCodes.And;

    public virtual JoinJudgeResult Evaluate(JoinPolicyContext ctx) =>
        ThresholdJoinHelper.Evaluate(ctx);
}
