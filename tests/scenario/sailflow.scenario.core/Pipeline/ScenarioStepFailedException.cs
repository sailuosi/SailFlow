namespace sailflow.scenario.core.Pipeline;

/// <summary>Host 步骤执行失败（可被 allowFailure 吞掉并记入 stepOutcomes）。</summary>
public sealed class ScenarioStepFailedException : Exception
{
    public ScenarioStepFailedException(string verb, string? errorCode, string? reasonCode, string message)
        : base(message)
    {
        Verb = verb;
        ErrorCode = errorCode;
        ReasonCode = reasonCode;
    }

    public string Verb { get; }
    public string? ErrorCode { get; }
    public string? ReasonCode { get; }
}
