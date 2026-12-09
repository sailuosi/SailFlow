namespace sailflow.join;

/// <summary>汇聚策略。内置禁止 sealed；同 Type 后注册覆盖。</summary>
public interface IJoinPolicy
{
    /// <summary>策略 Type 码（与 sf:joinActivate / sf:joinLeave 对应）。</summary>
    string Type { get; }

    /// <summary>按上下文判定 Activate/Depart 等结果。</summary>
    JoinJudgeResult Evaluate(JoinPolicyContext ctx);
}
