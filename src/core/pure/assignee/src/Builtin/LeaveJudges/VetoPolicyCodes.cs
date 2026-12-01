using sailflow.run;

namespace sailflow.assignee.Builtin;

/// <summary>会签 Leave Params <c>vetoPolicy</c> 闭集；缺省 <see cref="Any"/>。</summary>
public static class VetoPolicyCodes
{
    public const string Any = "Any";
    public const string Threshold = "Threshold";
    public const string Soft = "Soft";

    /// <summary>解析策略；空白 → Any；非法 → false 且 <paramref name="policy"/> 为空。</summary>
    public static bool TryResolve(string? raw, out string policy)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            policy = Any;
            return true;
        }

        var t = raw.Trim();
        if (string.Equals(t, Any, StringComparison.OrdinalIgnoreCase))
        {
            policy = Any;
            return true;
        }

        if (string.Equals(t, Threshold, StringComparison.OrdinalIgnoreCase))
        {
            policy = Threshold;
            return true;
        }

        if (string.Equals(t, Soft, StringComparison.OrdinalIgnoreCase))
        {
            policy = Soft;
            return true;
        }

        policy = "";
        return false;
    }

    /// <summary>空白→Any；非法值抛 <see cref="WfAssigneeException"/>（LeaveConfigInvalid），禁止当业务 NotPassed。</summary>
    public static string ResolveOrThrow(string? raw)
    {
        if (TryResolve(raw, out var policy))
            return policy;

        throw new WfAssigneeException(
            AssigneeReasonCodes.LeaveConfigInvalid,
            $"Unknown vetoPolicy '{raw}'. Use Any|Threshold|Soft. ReasonCode="
            + AssigneeReasonCodes.LeaveConfigInvalid);
    }
}
