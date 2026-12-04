namespace sailflow.join;

/// <summary>内置汇聚策略 Type 字符串（禁止用 enum 作分发键）。</summary>
public static class JoinPolicyTypeCodes
{
    public const string And = "And";
    public const string Or = "Or";
    public const string XOr = "XOr";
}
