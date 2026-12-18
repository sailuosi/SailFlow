using sailflow.scenario.core.Model;
using sailflow.scenario.core.Pipeline;

namespace sailflow.scenario.core.Abstractions;

public interface IScenarioHost
{
    void EnsureEnvironment(string dbPath);
    void EnsureProcess(ScenarioPackage package);
    void EnsureSeed(ScenarioPackage package);
    void ExecuteStep(ScenarioStep step, StepOverrides? overrides, RunContext ctx);
    ScenarioSnapshot CreateSnapshot(RunContext ctx);
    void DeleteInstance(string processInstanceId, bool forced = true);
}

public sealed class StepOverrides
{
    public string? Actor { get; init; }
    public Dictionary<string, string>? Args { get; init; }
}
