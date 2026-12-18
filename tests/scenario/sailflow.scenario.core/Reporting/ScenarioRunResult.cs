namespace sailflow.scenario.core.Reporting;

public sealed class ScenarioRunResult
{
    public required string ScenarioId { get; init; }
    public required string Suite { get; init; }
    public required string Mode { get; init; }
    public required string Result { get; init; }
    public string? Phase { get; init; }
    public long DurationMs { get; init; }
    public string? DbPath { get; init; }
    public string? ProcessInstanceId { get; init; }
    public string? Message { get; init; }
    public List<AssertFailure> Failures { get; init; } = [];
}

public sealed class AssertFailure
{
    public required string Path { get; init; }
    public string? Expected { get; init; }
    public string? Actual { get; init; }
    public string? Message { get; init; }
}
