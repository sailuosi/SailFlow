namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 选人预览用的 Scope Type。旧 Mode 名 <c>ApproverPick</c> / <c>StarterPick</c> 不是范围键。
/// </summary>
public static class SailScopeTypeNormalizer
{
    public static bool IsLegacyModeName(string? type)
    {
        var t = (type ?? "").Trim();
        return string.Equals(t, "ApproverPick", StringComparison.OrdinalIgnoreCase)
               || string.Equals(t, "StarterPick", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>空白或旧 Mode 名 → 空（任意人）；其余原样修剪。</summary>
    public static string? ForPreview(string? type)
    {
        var t = (type ?? "").Trim();
        if (string.IsNullOrEmpty(t) || IsLegacyModeName(t))
            return null;
        return t;
    }
}
