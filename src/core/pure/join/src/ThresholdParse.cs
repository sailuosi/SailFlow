namespace sailflow.join;

/// <summary>
/// 单串 threshold：空=全到齐；以 ASCII % 结尾=比例；否则绝对数量（不强制整数）。
/// 比较由调用方做到达/分母 &gt;= 或 到达 &gt;= N。
/// </summary>
public readonly struct ThresholdSpec
{
    public bool IsRate { get; init; }
    public double Value { get; init; }
    public bool IsFull { get; init; }

    public static ThresholdSpec Full => new() { IsRate = true, Value = 1.0, IsFull = true };
}

public static class ThresholdParse
{
    public static bool TryParse(string? raw, out ThresholdSpec spec, out string? error)
    {
        spec = default;
        error = null;
        if (string.IsNullOrWhiteSpace(raw))
        {
            spec = ThresholdSpec.Full;
            return true;
        }

        var s = raw.Trim();
        if (s.EndsWith('%'))
        {
            var numPart = s[..^1].Trim();
            if (!double.TryParse(numPart, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var pct))
            {
                error = "Invalid rate threshold: " + raw;
                return false;
            }

            spec = new ThresholdSpec { IsRate = true, Value = pct / 100.0, IsFull = pct >= 100.0 };
            return true;
        }

        if (s.IndexOf('％') >= 0)
        {
            error = "Fullwidth percent not allowed; use ASCII %";
            return false;
        }

        if (!double.TryParse(s, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var count))
        {
            error = "Invalid count threshold: " + raw;
            return false;
        }

        spec = new ThresholdSpec { IsRate = false, Value = count, IsFull = false };
        return true;
    }

    /// <summary>到达数是否达到阈值（&gt;=）。分母&lt;=0 时比例视为未过。</summary>
    public static bool IsSatisfied(ThresholdSpec spec, int arrived, int denominator)
    {
        if (spec.IsRate)
        {
            if (denominator <= 0)
                return false;
            return (double)arrived / denominator >= spec.Value;
        }

        return arrived >= spec.Value;
    }

    public static string? GetThresholdString(IDictionary<string, object?>? parameters)
    {
        if (parameters == null || !parameters.TryGetValue("threshold", out var v) || v == null)
            return null;
        return v switch
        {
            string s => s,
            _ => Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture)
        };
    }
}
