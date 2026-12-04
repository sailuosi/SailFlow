namespace sailflow.join;

/// <summary>汇聚策略。内置禁止 sealed；同 Type 后注册覆盖。</summary>
public interface IJoinPolicy
{
    string Type { get; }

    JoinJudgeResult Evaluate(JoinPolicyContext ctx);
}
