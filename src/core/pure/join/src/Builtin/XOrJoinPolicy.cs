namespace sailflow.join.Builtin;

/// <summary>异或汇聚：每次到达立即通过当前相位（忽略 threshold）。禁止 sealed。</summary>
public class XOrJoinPolicy : IJoinPolicy
{
    public virtual string Type => JoinPolicyTypeCodes.XOr;

    public virtual JoinJudgeResult Evaluate(JoinPolicyContext ctx)
    {
        var byBranches = BranchMatchJoinHelper.TryEvaluate(ctx);
        if (byBranches != null)
            return byBranches;

        var phase = ctx.Request?.Phase ?? JoinPhase.Depart;
        if (string.Equals(phase, JoinPhase.Activate, StringComparison.OrdinalIgnoreCase))
            return JoinJudgeResult.Activate("XOrImmediate", "XOr join activates on each arrival.");
        return JoinJudgeResult.Depart("XOrImmediate", "XOr join departs on each arrival.");
    }
}
