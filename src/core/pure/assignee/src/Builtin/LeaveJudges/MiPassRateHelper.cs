using sailflow.assignee;
using sailflow.data;
using sailflow.utils;
using sailflow.xml;

namespace sailflow.assignee.Builtin;

/// <summary>
/// 会签/协办通过率：优先 <see cref="LeaveSeatSnapshot"/> EffectiveWeight；无 Seats 时回落子 AI 人头。
/// 拒绝策略读 <c>vetoPolicy</c>（缺省 Any）；Soft 结清未过 → AllSettledShort。
/// </summary>
public static class MiPassRateHelper
{
    public static LeaveJudgeResult Evaluate(
        ActivityInstanceEntity main,
        IList<ActivityInstanceEntity> children,
        float? completeCountOrRateOverride = null,
        string? compareOverride = null,
        string? vetoPolicy = null)
        => Evaluate(main, children, seats: null, completeCountOrRateOverride, compareOverride, vetoPolicy);

    public static LeaveJudgeResult Evaluate(
        ActivityInstanceEntity main,
        IList<ActivityInstanceEntity> children,
        IList<LeaveSeatSnapshot>? seats,
        float? completeCountOrRateOverride = null,
        string? compareOverride = null,
        string? vetoPolicy = null)
    {
        if (main == null)
            return LeaveJudgeResult.Waiting("NoMain", "MainActivityInstance required.");

        var policy = VetoPolicyCodes.ResolveOrThrow(vetoPolicy);

        var seatList = seats != null && seats.Count > 0
            ? seats.ToList()
            : LeaveSeatProjector.FromChildActivities(
                children ?? Array.Empty<ActivityInstanceEntity>());

        if (seatList.Count == 0)
            return LeaveJudgeResult.Waiting("NoChildren", "No MI seats yet.");

        var merge = main.MergeType ?? (short)MergeTypeEnum.Parallel;
        if (merge != (short)MergeTypeEnum.Sequence && merge != (short)MergeTypeEnum.Parallel)
            return LeaveJudgeResult.Waiting("UnknownMerge", $"Unknown MergeType={merge}");

        var agreed = EffectiveWeightHelper.SumAgreedEffective(seatList);
        var refused = EffectiveWeightHelper.SumRefusedEffective(seatList);
        var denominator = EffectiveWeightHelper.SumDenominator(seatList);

        if (policy == VetoPolicyCodes.Any && refused > 0)
            return LeaveJudgeResult.NotPassed("AnyVeto", "Countersign any refuse rejects the node.");

        var compareType = ResolveCompareType(compareOverride);
        var threshold = completeCountOrRateOverride;
        if (threshold == null)
        {
            // 无 Params：全员同意（分母权）。不再读 MultiSignDetail/主 AI CompleteOrder 当通过率。
            compareType = (short)CompareTypeEnum.Count;
            threshold = (float)(denominator > 0 ? denominator : seatList.Count);
        }

        var sequence = merge == (short)MergeTypeEnum.Sequence;
        return EvaluateWeighted(agreed, refused, denominator, seatList, threshold.Value, compareType, sequence, policy);
    }

    /// <summary>组内协办：按席位 + completeCount/Rate + vetoPolicy 判定 Done/Failed/Pending。</summary>
    public static LeaveJudgeResult EvaluateGroupSeats(
        IList<LeaveSeatSnapshot> seats,
        ConfigPair? config)
    {
        if (seats == null || seats.Count == 0)
            return LeaveJudgeResult.Waiting("NoSeats", "Empty group seats.");

        var vetoRaw = ConfigPairParams.GetString(config, "vetoPolicy");
        var policy = VetoPolicyCodes.ResolveOrThrow(vetoRaw);
        IReadOnlyList<LeaveSeatSnapshot> seatList = seats as IReadOnlyList<LeaveSeatSnapshot> ?? seats.ToList();
        var agreed = EffectiveWeightHelper.SumAgreedEffective(seatList);
        var refused = EffectiveWeightHelper.SumRefusedEffective(seatList);
        var denominator = EffectiveWeightHelper.SumDenominator(seatList);

        if (policy == VetoPolicyCodes.Any && refused > 0)
            return LeaveJudgeResult.NotPassed("AnyVeto", "Group countersign any refuse rejects the node.");

        float threshold;
        short compareType;
        var count = ConfigPairParams.GetFloat(config, "completeCount");
        var rate = ConfigPairParams.GetFloat(config, "completeRate");
        if (count != null)
        {
            threshold = count.Value;
            compareType = (short)CompareTypeEnum.Count;
        }
        else if (rate != null)
        {
            threshold = rate.Value;
            compareType = (short)CompareTypeEnum.Percentage;
        }
        else
        {
            compareType = (short)CompareTypeEnum.Count;
            threshold = (float)(denominator > 0 ? denominator : seatList.Count);
        }

        return EvaluateWeighted(agreed, refused, denominator, seatList, threshold, compareType, sequence: false, policy);
    }

    /// <summary>抢办：任一有效同意即 Passed。</summary>
    public static LeaveJudgeResult EvaluateRace(IList<ActivityInstanceEntity> children)
        => EvaluateRace(LeaveSeatProjector.FromChildActivities(
            children ?? Array.Empty<ActivityInstanceEntity>()));

    public static LeaveJudgeResult EvaluateRace(IList<LeaveSeatSnapshot>? seats)
    {
        var seatList = seats?.ToList() ?? new List<LeaveSeatSnapshot>();
        if (seatList.Count == 0)
            return LeaveJudgeResult.Waiting("NoChildren", "No seats for race.");

        if (EffectiveWeightHelper.SumAgreedEffective(seatList) > 0)
            return LeaveJudgeResult.Passed("Race", "At least one agreed.");

        var openOrPending = seatList.Any(s =>
            s != null
            && !s.ClosedOrCancelled
            && !s.Agreed
            && !s.Refused
            && !s.Abstain);
        if (!openOrPending)
            return LeaveJudgeResult.NotPassed("RaceAllRefused", "All settled without agree.");

        return LeaveJudgeResult.Waiting("RacePending", "Waiting for first agree.");
    }

    private static short ResolveCompareType(string? compareOverride)
    {
        if (string.Equals(compareOverride, "Percentage", StringComparison.OrdinalIgnoreCase)
            || string.Equals(compareOverride, "Rate", StringComparison.OrdinalIgnoreCase))
            return (short)CompareTypeEnum.Percentage;
        return (short)CompareTypeEnum.Count;
    }

    private static bool HasOpenSeat(IReadOnlyList<LeaveSeatSnapshot> seats) =>
        seats.Any(s =>
            s != null
            && !s.ClosedOrCancelled
            && !s.Agreed
            && !s.Refused
            && !s.Abstain);

    private static LeaveJudgeResult EvaluateWeighted(
        decimal agreed,
        decimal refused,
        decimal denominator,
        IReadOnlyList<LeaveSeatSnapshot> seats,
        float threshold,
        short compareType,
        bool sequence,
        string policy)
    {
        var need = ToThresholdDecimal(threshold);

        if (compareType == (short)CompareTypeEnum.Count)
        {
            decimal allCount = sequence
                ? Math.Max(denominator, seats.Count)
                : (denominator > 0 ? denominator : seats.Count);
            if (allCount <= 0)
                allCount = seats.Count;

            if (agreed >= need)
                return LeaveJudgeResult.Passed("CountReached", "Agreed weight reached threshold.");

            // Soft / Threshold / Any（已无拒绝短路）：无打开席且未达阈 → 收口，禁止死等
            if (!HasOpenSeat(seats))
                return LeaveJudgeResult.NotPassed("AllSettledShort",
                    "All seats settled; agreed weight short of threshold.");

            if (policy == VetoPolicyCodes.Soft)
                return LeaveJudgeResult.Waiting("CountPending", "Need more approvals (soft veto).");

            // Threshold（Any 拒绝已在上游短路）
            if (refused > allCount - need)
                return LeaveJudgeResult.NotPassed("CountRefused", "Refused exceeded allowance.");
            return LeaveJudgeResult.Waiting("CountPending", "Need more approvals.");
        }

        if (compareType == (short)CompareTypeEnum.Percentage)
        {
            var all = denominator > 0 ? denominator : seats.Count;
            if (all <= 0)
                return LeaveJudgeResult.Waiting("NoChildren", "Empty seats.");

            if (agreed / all >= need)
                return LeaveJudgeResult.Passed("RateReached", "Agree rate reached threshold.");

            if (!HasOpenSeat(seats))
                return LeaveJudgeResult.NotPassed("AllSettledShort",
                    "All seats settled; agree rate short of threshold.");

            if (policy == VetoPolicyCodes.Soft)
                return LeaveJudgeResult.Waiting("RatePending", "Need more approvals (soft veto).");

            if (refused / all > 1m - need)
                return LeaveJudgeResult.NotPassed("RateRefused", "Refuse rate exceeded.");
            return LeaveJudgeResult.Waiting("RatePending", "Need more approvals.");
        }

        return LeaveJudgeResult.Waiting("UnknownCompare", $"Unknown CompareType={compareType}");
    }

    /// <summary>
    /// float 阈值转 decimal 后按 6 位收敛，避免 0.6m/1m 与 0.6f 二进制误差导致刚好达阈仍 Waiting。
    /// </summary>
    static decimal ToThresholdDecimal(float threshold)
        => Math.Round((decimal)threshold, 6, MidpointRounding.AwayFromZero);
}
