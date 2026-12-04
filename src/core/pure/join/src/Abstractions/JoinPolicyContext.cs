namespace sailflow.join;

/// <summary>策略求值上下文。</summary>
public class JoinPolicyContext
{
    public JoinInvokeRequest Request { get; set; } = null!;

    public JoinConfigPair Config { get; set; } = null!;

    /// <summary><see cref="JoinPhase"/>。</summary>
    public string Phase => Request?.Phase ?? "";
}
