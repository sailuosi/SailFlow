namespace sailflow.join;

/// <summary>汇聚判定决策码（string，禁止 enum 分发）。</summary>
public static class JoinDecisions
{
    /// <summary>
    /// Waiting。
    /// </summary>
    public const string Waiting = "Waiting";
    /// <summary>
    /// Activate。
    /// </summary>
    public const string Activate = "Activate";
    /// <summary>
    /// Depart。
    /// </summary>
    public const string Depart = "Depart";
    /// <summary>
    /// Reject。
    /// </summary>
    public const string Reject = "Reject";
}
