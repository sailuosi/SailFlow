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
    /// <summary>调试钩子 / 通知 / 引擎日志轨迹（工作台「失败对照」主数据源）。</summary>
    public List<AssertFailure> Traces { get; init; } = [];
    /// <summary>执行前现场（步骤跑之前；无实例时仅 seed）。</summary>
    public SceneView? SceneBefore { get; init; }
    /// <summary>执行后现场（断言前快照）。</summary>
    public SceneView? SceneAfter { get; init; }
    /// <summary>失败保留实例时给调试工作台/SQL 排查的提示。</summary>
    public string? WorkbenchHint { get; init; }
    public List<string> LogLines { get; init; } = [];
}

public sealed class AssertFailure
{
    public required string Path { get; init; }
    public string? Expected { get; init; }
    public string? Actual { get; init; }
    public string? Message { get; init; }
}
