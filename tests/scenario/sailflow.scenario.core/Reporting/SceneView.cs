namespace sailflow.scenario.core.Reporting;

/// <summary>一次运行的现场快照（流程/活动/任务/轨迹），供工作台执行前/后对照。</summary>
public sealed class SceneView
{
    public string Phase { get; init; } = ""; // before | after
    public string? ProcessInstanceId { get; init; }
    public string? ProcessStatus { get; init; }
    public string? BizPK { get; init; }
    public string Summary { get; init; } = "";
    public List<SceneField> ProcessFields { get; init; } = [];
    public List<SceneCard> OpenTasks { get; init; } = [];
    public List<SceneCard> Tasks { get; init; } = [];
    public List<SceneCard> Activities { get; init; } = [];
    public List<SceneCard> Tracks { get; init; } = [];
    public List<SceneField> SeedActors { get; init; } = [];
}

public sealed class SceneField
{
    public required string Key { get; init; }
    public string Value { get; init; } = "";
}

/// <summary>子表行卡片：列表用可视化组合；弹窗用 Fields 详细表单。</summary>
public sealed class SceneCard
{
    public string Title { get; init; } = "";
    public string Badge { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public string Meta { get; init; } = "";
    public string Detail { get; init; } = "";
    public List<string> Chips { get; init; } = [];
    /// <summary>点击标题弹窗展示的完整字段。</summary>
    public List<SceneField> Fields { get; init; } = [];
}
