namespace sailflow.join;

/// <summary>汇聚判定决策码（string，禁止 enum 分发）。</summary>
public static class JoinDecisions
{
    public const string Waiting = "Waiting";
    public const string Activate = "Activate";
    public const string Depart = "Depart";
    public const string Reject = "Reject";
}
