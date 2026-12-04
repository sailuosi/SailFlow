namespace sailflow.join.Builtin;

/// <summary>或汇聚：分母=Split 已发支；threshold 缺省全到齐。禁止 sealed。</summary>
public class OrJoinPolicy : IJoinPolicy
{
    public virtual string Type => JoinPolicyTypeCodes.Or;

    public virtual JoinJudgeResult Evaluate(JoinPolicyContext ctx) =>
        ThresholdJoinHelper.Evaluate(ctx);
}
