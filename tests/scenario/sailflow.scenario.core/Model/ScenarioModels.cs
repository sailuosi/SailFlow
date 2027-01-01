using System.Text.Json;
using System.Text.Json.Serialization;

namespace sailflow.scenario.core.Model;

public sealed class ScenarioPackage
{
    public required string Id { get; init; }
    public required string Suite { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public string? MapsTo { get; init; }
    public List<string> Tags { get; init; } = [];
    public bool Experimental { get; init; }
    public required ProcessRef Process { get; init; }
    /// <summary>可选伴随流程定义。引用子流程场景须先落下被调子件。</summary>
    public List<ProcessRef> Companions { get; init; } = [];
    public ScenarioSeed Seed { get; init; } = new();
    public List<ScenarioStep> Steps { get; init; } = [];
    public required ScenarioExpect Expect { get; init; }
    public ScenarioOptions Options { get; init; } = new();
    /// <summary>中途快照：附着已有实例并可选从某步继续。</summary>
    public ScenarioSnapshotSpec? Snapshot { get; init; }

    /// <summary>场景目录绝对路径（加载后填充）。</summary>
    [JsonIgnore]
    public string PackageDirectory { get; set; } = "";

    /// <summary>解析后的流程定义文件绝对路径。</summary>
    [JsonIgnore]
    public string ResolvedProcessFile { get; set; } = "";

    /// <summary>解析后的伴随流程定义绝对路径，与 <see cref="Companions"/> 同序。</summary>
    [JsonIgnore]
    public List<string> ResolvedCompanionFiles { get; set; } = [];

    /// <summary>解析后的快照文件绝对路径（若有）。</summary>
    [JsonIgnore]
    public string? ResolvedSnapshotFile { get; set; }
}

public sealed class ProcessRef
{
    public string? File { get; init; }
    public string? Ref { get; init; }
    public string? ProcessId { get; init; }
    public string Version { get; init; } = "1";
}

public sealed class ScenarioSeed
{
    public Dictionary<string, ScenarioActor> Actors { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, JsonElement>? Variables { get; init; }
    public string? BusinessKey { get; init; }
    /// <summary>发起写入实例的 BizChannel；空则宿主默认 <c>scenario</c>。</summary>
    public string? BizChannel { get; init; }
}

public sealed class ScenarioActor
{
    public required string UserId { get; init; }
    public string? UserName { get; init; }
    public string? DeptId { get; init; }
    public List<string>? Roles { get; init; }
    /// <summary>写入 Performer.GroupId（GroupRace / Captain 等组 Leave）。</summary>
    public string? GroupId { get; init; }
    /// <summary>写入 Performer.GroupRole（如 Leader）。</summary>
    public string? GroupRole { get; init; }
    /// <summary>写入 Performer.Weight（票权；缺省由引擎落成 1）。</summary>
    public decimal? Weight { get; init; }
    /// <summary>写入 Performer.AssigneeRole：0 主办 · 1 协办 · 2 知会；缺省不打戳（视为主办）。</summary>
    public int? AssigneeRole { get; init; }
}

public sealed class ScenarioStep
{
    public string? Id { get; init; }
    public required string Verb { get; init; }
    public string? Actor { get; init; }
    public Dictionary<string, JsonElement>? Args { get; init; }
    public bool AllowFailure { get; init; }
    public string? Note { get; init; }
}

public sealed class ScenarioExpect
{
    public ProcessInstanceExpect? ProcessInstance { get; init; }
    public OpenTasksExpect? OpenTasks { get; init; }
    /// <summary>离开席：须存在指定 actor 的待办/活动落在给定终态。</summary>
    public List<LeftSeatExpect> LeftSeats { get; init; } = [];
    public TracksExpect? Tracks { get; init; }
    public HooksExpect? Hooks { get; init; }
    /// <summary>运行期日志须包含的子串（有序子序列，大小写不敏感）。</summary>
    public List<string> LogContains { get; init; } = [];
    /// <summary>负向/允许失败步的终态核对。</summary>
    public List<StepOutcomeExpect> StepOutcomes { get; init; } = [];
    /// <summary>只读 query 步的终态核对。</summary>
    public List<QueryExpect> Queries { get; init; } = [];
}

public sealed class QueryExpect
{
    public string? StepId { get; init; }
    public string? Verb { get; init; }
    public int? Count { get; init; }
    public bool? Empty { get; init; }
    public List<string>? ContainsActors { get; init; }
    public List<string>? ExcludesActors { get; init; }
    public List<string>? ActivityIds { get; init; }
    public List<string>? ActivityNames { get; init; }
    public string? TaskState { get; init; }
    /// <summary>本步唯一待办的 TaskId 须等于指定 query 步捕获值（前加签/委派重开原号）。</summary>
    public string? SameTaskIdAsStep { get; init; }
    public bool? IsLastTask { get; init; }
    public List<string>? NextActivityIds { get; init; }
    public List<string>? NextActivityNames { get; init; }
    /// <summary>预览下一跳中不得出现的 ActivityId（Disabled 节点仍算出现）。</summary>
    public List<string>? ExcludesNextActivityIds { get; init; }
    /// <summary>预览中 Disabled=true 的 ActivityId。</summary>
    public List<string>? NextDisabledActivityIds { get; init; }
    /// <summary>预览下一跳 Users 的 UserId（actor 键或 userId）。</summary>
    public List<string>? NextUserIds { get; init; }
    public List<string>? PreviousActivityIds { get; init; }
    public bool? HasGatewayPassed { get; init; }
}

public sealed class StepOutcomeExpect
{
    public string? StepId { get; init; }
    public bool? Success { get; init; }
    /// <summary>子串匹配 ExceptionType / ReasonCode / Message（大小写不敏感）。</summary>
    public string? ErrorCode { get; init; }
}

/// <summary>中途快照附着说明（可内联或 ref 文件）。</summary>
public sealed class ScenarioSnapshotSpec
{
    public string? File { get; init; }
    public string? Ref { get; init; }
    public string? ProcessInstanceId { get; init; }
    public string? ProcessId { get; init; }
    public string? Version { get; init; }
    public string? BizPk { get; init; }
    /// <summary>从该 step.id 起执行（之前跳过）；缺省则跑完整 steps。</summary>
    public string? FromStep { get; init; }
}

/// <summary>写出/读入的快照载荷。</summary>
public sealed class ScenarioSnapshotPayload
{
    public string? ProcessInstanceId { get; init; }
    public string? ProcessId { get; init; }
    public string? Version { get; init; }
    public string? BizPk { get; init; }
    public string? DbPath { get; init; }
    public string? ScenarioId { get; init; }
    public string? Suite { get; init; }
}

public sealed class ProcessInstanceExpect
{
    public string? Status { get; init; }
    public List<string>? StatusIn { get; init; }
    public string? NotStatus { get; init; }
    /// <summary>为 true 时实例结束时间须为空（返签后清 Ended*）。</summary>
    public bool? EndedDateTimeEmpty { get; init; }
}

public sealed class OpenTasksExpect
{
    public int? Count { get; init; }
    /// <summary>actor 键或 userId；断言时按 Snapshot.ActorUserIds 解析。</summary>
    public List<string>? ContainsActors { get; init; }
    /// <summary>打开任务须覆盖的活动定义 Id（如 UserTask_Dept）。</summary>
    public List<string>? ContainsActivityIds { get; init; }
}

public sealed class LeftSeatExpect
{
    /// <summary>actor 键或 userId。</summary>
    public string? Actor { get; init; }
    /// <summary>活动定义 Id，如 UserTask_1。</summary>
    public string? ActivityId { get; init; }
    /// <summary>待办终态，如 withdrawed / sendBacked。</summary>
    public string? TaskState { get; init; }
    /// <summary>活动终态，如 withdrawed / sendbacked。</summary>
    public string? ActivityState { get; init; }
}

public sealed class TracksExpect
{
    /// <summary>orderedSubtree（默认）或 exact。</summary>
    public string Match { get; init; } = "orderedSubtree";
    /// <summary>期望轨迹动词序列，如 forward / sendback / approve。</summary>
    public List<string> Verbs { get; init; } = [];
    /// <summary>无边办理痕迹，形如 kind:verbId（transition:signforward）。</summary>
    public List<string> CommandVerbs { get; init; } = [];
    /// <summary>这些活动发出的 Forward/Loop 连线须已标撤回作废。</summary>
    public List<string> InvalidForwardFrom { get; init; } = [];
    /// <summary>这些活动上的无边 Run 须已标撤回作废。</summary>
    public List<string> InvalidRunFrom { get; init; } = [];
}

public sealed class HooksExpect
{
    public string Match { get; init; } = "orderedSubtree";
    public List<HookCallExpect> Calls { get; init; } = [];
    public List<string> Never { get; init; } = [];
    public Dictionary<string, int> Counts { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class HookCallExpect
{
    public required string Hook { get; init; }
    public string? Event { get; init; }
    public Dictionary<string, string>? Payload { get; init; }
}

public sealed class ScenarioOptions
{
    public bool KeepOnFailure { get; init; }
    public int? TimeoutMs { get; init; }
    public List<string> Requires { get; init; } = [];
    /// <summary>bizhooks：探针 Notifier 不记账（对齐调试抑制推送；业务 Hook 仍记账）。</summary>
    public bool SuppressNotifier { get; init; }
}
