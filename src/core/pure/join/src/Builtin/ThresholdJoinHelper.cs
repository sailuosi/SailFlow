namespace sailflow.join.Builtin;

/// <summary>And/Or/EOr 共用：按 threshold 判定；相位 Activate→Activate，Depart→Depart。</summary>
internal static class ThresholdJoinHelper
{
    public static JoinJudgeResult Evaluate(JoinPolicyContext ctx, bool defaultCancelRemaining = false)
    {
        var req = ctx.Request ?? throw new ArgumentNullException(nameof(ctx.Request));

        // P2：branches 非空时优先指定支；否则走 threshold
        var byBranches = BranchMatchJoinHelper.TryEvaluate(ctx, defaultCancelRemaining);
        if (byBranches != null)
            return byBranches;

        var raw = ThresholdParse.GetThresholdString(ctx.Config?.Params);
        if (!ThresholdParse.TryParse(raw, out var spec, out var error))
            return JoinJudgeResult.Reject("BadThreshold", error);

        var arrived = req.ArrivedCount;
        var denom = req.Denominator;
        if (!ThresholdParse.IsSatisfied(spec, arrived, denom))
            return JoinJudgeResult.Waiting("ThresholdPending",
                $"arrived={arrived}, denom={denom}, threshold={raw ?? "(full)"}");

        var cancel = ReadCancelRemaining(ctx.Config?.Params, defaultCancelRemaining);
        var phase = req.Phase ?? JoinPhase.Depart;
        if (string.Equals(phase, JoinPhase.Activate, StringComparison.OrdinalIgnoreCase))
        {
            var r = JoinJudgeResult.Activate("ThresholdMet", "Activate threshold satisfied.");
            r.CancelRemainingBranches = cancel;
            return r;
        }

        var d = JoinJudgeResult.Depart("ThresholdMet", "Depart threshold satisfied.");
        d.CancelRemainingBranches = cancel;
        return d;
    }

    static bool ReadCancelRemaining(IDictionary<string, object?>? parameters, bool defaultValue)
    {
        if (parameters == null || !parameters.TryGetValue("cancelRemaining", out var v) || v == null)
            return defaultValue;
        return v switch
        {
            bool b => b,
            string s when bool.TryParse(s, out var pb) => pb,
            _ => defaultValue
        };
    }
}
