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
    public ScenarioSeed Seed { get; init; } = new();
    public List<ScenarioStep> Steps { get; init; } = [];
    public required ScenarioExpect Expect { get; init; }
    public ScenarioOptions Options { get; init; } = new();

    /// <summary>场景目录绝对路径（加载后填充）。</summary>
    [JsonIgnore]
    public string PackageDirectory { get; set; } = "";

    /// <summary>解析后的流程定义文件绝对路径。</summary>
    [JsonIgnore]
    public string ResolvedProcessFile { get; set; } = "";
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
}

public sealed class ScenarioActor
{
    public required string UserId { get; init; }
    public string? UserName { get; init; }
    public string? DeptId { get; init; }
    public List<string>? Roles { get; init; }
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
}

public sealed class ProcessInstanceExpect
{
    public string? Status { get; init; }
    public List<string>? StatusIn { get; init; }
    public string? NotStatus { get; init; }
}

public sealed class OpenTasksExpect
{
    public int? Count { get; init; }
    public List<string>? ContainsActors { get; init; }
}

public sealed class ScenarioOptions
{
    public bool KeepOnFailure { get; init; }
    public int? TimeoutMs { get; init; }
    public List<string> Requires { get; init; } = [];
}
