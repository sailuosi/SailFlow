namespace sailflow.join.Builtin;

/// <summary>
/// Params <c>branches</c> 指定支判定；非空时优先于 threshold。
/// <c>branchMode</c>：All（默认，指定全部到齐）| Any（指定任一）。
/// </summary>
internal static class BranchMatchJoinHelper
{
    /// <summary>未配置 branches 时返回 null，交回 threshold / 默认逻辑。</summary>
    public static JoinJudgeResult? TryEvaluate(JoinPolicyContext ctx, bool defaultCancelRemaining = false)
    {
        var req = ctx.Request ?? throw new ArgumentNullException(nameof(ctx.Request));
        var designated = ReadBranches(ctx.Config?.Params);
        if (designated.Count == 0)
            return null;

        var mode = ReadBranchMode(ctx.Config?.Params);
        var arrived = CollectArrived(req);
        var satisfied = mode == BranchMode.Any
            ? designated.Any(d => arrived.Contains(d))
            : designated.All(d => arrived.Contains(d));

        if (!satisfied)
        {
            return JoinJudgeResult.Waiting(
                "BranchesPending",
                $"mode={mode}, need=[{string.Join(",", designated)}], arrived=[{string.Join(",", arrived)}]");
        }

        var cancel = ReadCancelRemaining(ctx.Config?.Params, defaultCancelRemaining);
        var phase = req.Phase ?? JoinPhase.Depart;
        if (string.Equals(phase, JoinPhase.Activate, StringComparison.OrdinalIgnoreCase))
        {
            var r = JoinJudgeResult.Activate("BranchesMet", "Designated branches satisfied for Activate.");
            r.CancelRemainingBranches = cancel;
            return r;
        }

        var d = JoinJudgeResult.Depart("BranchesMet", "Designated branches satisfied for Depart.");
        d.CancelRemainingBranches = cancel;
        return d;
    }

    static HashSet<string> CollectArrived(JoinInvokeRequest req)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (req.ArrivedTransitionIds != null)
        {
            foreach (var id in req.ArrivedTransitionIds)
            {
                if (!string.IsNullOrWhiteSpace(id))
                    set.Add(id.Trim());
            }
        }

        if (!string.IsNullOrWhiteSpace(req.CurrentTransitionId))
            set.Add(req.CurrentTransitionId.Trim());
        return set;
    }

    static List<string> ReadBranches(IDictionary<string, object?>? parameters)
    {
        var list = new List<string>();
        if (parameters == null || !parameters.TryGetValue("branches", out var v) || v == null)
            return list;

        switch (v)
        {
            case string s:
                foreach (var part in s.Split(new[] { ',', ';', '|', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var t = part.Trim();
                    if (t.Length > 0 && !list.Contains(t, StringComparer.OrdinalIgnoreCase))
                        list.Add(t);
                }
                break;
            case object[] arr:
                foreach (var item in arr)
                {
                    var t = Convert.ToString(item)?.Trim();
                    if (!string.IsNullOrEmpty(t) && !list.Contains(t, StringComparer.OrdinalIgnoreCase))
                        list.Add(t);
                }
                break;
            case IEnumerable<object?> enumerable:
                foreach (var item in enumerable)
                {
                    var t = Convert.ToString(item)?.Trim();
                    if (!string.IsNullOrEmpty(t) && !list.Contains(t, StringComparer.OrdinalIgnoreCase))
                        list.Add(t);
                }
                break;
        }

        return list;
    }

    static BranchMode ReadBranchMode(IDictionary<string, object?>? parameters)
    {
        if (parameters == null || !parameters.TryGetValue("branchMode", out var v) || v == null)
            return BranchMode.All;
        var s = Convert.ToString(v)?.Trim();
        if (string.Equals(s, "Any", StringComparison.OrdinalIgnoreCase)
            || string.Equals(s, "anyOf", StringComparison.OrdinalIgnoreCase))
            return BranchMode.Any;
        return BranchMode.All;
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

    enum BranchMode
    {
        All,
        Any
    }
}
