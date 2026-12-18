using sailflow.scenario.core.Abstractions;
using sailflow.scenario.core.Model;

namespace sailflow.scenario.core.Pipeline;

public sealed class RunContext
{
    public required ScenarioPackage Package { get; init; }
    public required string DbPath { get; init; }
    public string? ProcessId { get; set; }
    public string Version { get; set; } = "1";
    public string? ProcessInstanceId { get; set; }
    public string? BizPK { get; set; }
    public Dictionary<string, ScenarioActor> ActorMap { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class ScenarioSnapshot
{
    public string? ProcessInstanceId { get; init; }
    public string? ProcessStatus { get; init; }
    public int? ProcessStateCode { get; init; }
    public IReadOnlyList<OpenTaskInfo> OpenTasks { get; init; } = [];
    public IReadOnlyList<string> TrackVerbs { get; init; } = [];
    /// <summary>actor 键 → userId，供 containsActors 解析。</summary>
    public IReadOnlyDictionary<string, string> ActorUserIds { get; init; }
        = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}

public sealed class OpenTaskInfo
{
    public required string TaskId { get; init; }
    public string? UserId { get; init; }
    public string? UserName { get; init; }
    public string? ActivityId { get; init; }
    public short TaskState { get; init; }
}

public sealed class RunOptions
{
    public RunMode Mode { get; init; } = RunMode.Auto;
    public bool Keep { get; init; }
    public string? DbPath { get; init; }
    public Func<ScenarioStep, Task<StepOverrides?>>? ManualContinue { get; init; }
}

public enum RunMode
{
    Auto,
    Manual
}
