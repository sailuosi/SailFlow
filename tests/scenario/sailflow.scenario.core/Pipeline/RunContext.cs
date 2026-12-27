using sailflow.scenario.core.Abstractions;
using sailflow.scenario.core.Model;
using sailflow.scenario.core.Reporting;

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
    public List<string> LogLines { get; } = [];
    public List<StepOutcomeRecord> StepOutcomes { get; } = [];
    /// <summary>query 步采集：stepId → 结果。Assert 只读，CreateSnapshot 不重跑。</summary>
    public Dictionary<string, QueryCapture> Queries { get; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class StepOutcomeRecord
{
    public string? StepId { get; init; }
    public required string Verb { get; init; }
    public bool Success { get; init; }
    public string? ErrorCode { get; init; }
    public string? ReasonCode { get; init; }
    public string? Message { get; init; }
}

public sealed class ScenarioSnapshot
{
    public string? ProcessInstanceId { get; init; }
    public string? ProcessStatus { get; init; }
    public int? ProcessStateCode { get; init; }
    public DateTime? EndedDateTime { get; init; }
    public IReadOnlyList<OpenTaskInfo> OpenTasks { get; init; } = [];
    /// <summary>本实例全部待办席（含已离开），供 leftSeats 断言。</summary>
    public IReadOnlyList<LeftSeatInfo> LeftSeats { get; init; } = [];
    public IReadOnlyList<string> TrackVerbs { get; init; } = [];
    public IReadOnlyList<string> CommandTrackVerbs { get; init; } = [];
    /// <summary>已作废的 Forward/Loop 连线的 from 活动定义 Id。</summary>
    public IReadOnlyList<string> InvalidForwardFrom { get; init; } = [];
    /// <summary>已作废的无边 Run 的 from 活动定义 Id。</summary>
    public IReadOnlyList<string> InvalidRunFrom { get; init; } = [];
    public IReadOnlyList<string> LogLines { get; init; } = [];
    /// <summary>调试钩子 / 通知 / 日志的结构化轨迹。</summary>
    public IReadOnlyList<AssertFailure> Traces { get; init; } = [];
    /// <summary>现场实例详情（流程/活动/任务/轨迹）。</summary>
    public SceneView? Scene { get; init; }
    public IReadOnlyList<StepOutcomeRecord> StepOutcomes { get; init; } = [];
    /// <summary>actor 键 → userId，供 containsActors 解析。</summary>
    public IReadOnlyDictionary<string, string> ActorUserIds { get; init; }
        = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    /// <summary>query 步采集；CreateSnapshot 只拷贝，不重查。</summary>
    public IReadOnlyDictionary<string, QueryCapture> Queries { get; init; }
        = new Dictionary<string, QueryCapture>(StringComparer.OrdinalIgnoreCase);
}

public sealed class QueryCapture
{
    public required string Verb { get; init; }
    public string? Actor { get; init; }
    public string? UserId { get; init; }
    public IReadOnlyList<QueryTaskItem> Items { get; init; } = [];
    public int Total { get; init; }
    public IReadOnlyList<QueryNodeItem> NextNodes { get; init; } = [];
    public IReadOnlyList<QueryNodeItem> PreviousNodes { get; init; } = [];
    public bool? HasGatewayPassed { get; init; }
    public bool? IsLastTask { get; init; }
    public QueryTaskItem? TaskView { get; init; }
    public string? Error { get; init; }
}

public sealed class QueryTaskItem
{
    public string? TaskId { get; init; }
    public string? ProcessInstanceId { get; init; }
    public string? UserId { get; init; }
    public string? ActivityId { get; init; }
    public string? ActivityName { get; init; }
    public string? TaskState { get; init; }
}

public sealed class QueryNodeItem
{
    public string? ActivityId { get; init; }
    public string? ActivityName { get; init; }
    public bool Disabled { get; init; }
    public IReadOnlyList<string> UserIds { get; init; } = [];
}

public sealed class OpenTaskInfo
{
    public required string TaskId { get; init; }
    public string? UserId { get; init; }
    public string? UserName { get; init; }
    public string? ActivityId { get; init; }
    public short TaskState { get; init; }
    /// <summary>ActivityTypeEnum 短整型；用于优先办理 Task/MultiSign 而非 SubProcess 壳。</summary>
    public short ActivityType { get; init; }
}

public sealed class LeftSeatInfo
{
    public required string TaskId { get; init; }
    public string? UserId { get; init; }
    public string? ActivityId { get; init; }
    public string? TaskState { get; init; }
    public string? ActivityState { get; init; }
}

public sealed class RunOptions
{
    public RunMode Mode { get; init; } = RunMode.Auto;
    public bool Keep { get; init; }
    public string? DbPath { get; init; }
    /// <summary>CLI/壳覆盖：附着已有流程实例。</summary>
    public string? AttachProcessInstanceId { get; init; }
    /// <summary>从该 step.id 起跑（覆盖 scenario.snapshot.fromStep）。</summary>
    public string? FromStep { get; init; }
    /// <summary>跑完后写出快照 JSON（便于 --keep 后续附着）。</summary>
    public string? WriteSnapshotPath { get; init; }
    public Func<ScenarioStep, Task<StepOverrides?>>? ManualContinue { get; init; }
}

public enum RunMode
{
    Auto,
    Manual
}
