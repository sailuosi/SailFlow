namespace sailflow.join;

/// <summary>内置汇聚策略 Type 字符串（禁止用 enum 作分发键）。</summary>
public static class JoinPolicyTypeCodes
{
    /// <summary>
    /// And。
    /// </summary>
    public const string And = "And";
    /// <summary>
    /// Or。
    /// </summary>
    public const string Or = "Or";
    /// <summary>
    /// XOr。
    /// </summary>
    public const string XOr = "XOr";
    /// <summary>增强或合并（原 EOrJoin Count/Forced；缺省阻断余支）。</summary>
    public const string EOr = "EOr";
}
