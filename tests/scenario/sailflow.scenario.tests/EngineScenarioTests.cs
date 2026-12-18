using Xunit;

namespace sailflow.scenario.tests;

[Collection(ScenarioSuiteCollection.Name)]
public sealed class EngineScenarioTests
{
    readonly ScenarioSuiteFixture _fx;

    public EngineScenarioTests(ScenarioSuiteFixture fx) => _fx = fx;

    public static IEnumerable<object[]> Cases() => ScenarioSuiteFixture.ListIds("engine");

    [Theory]
    [MemberData(nameof(Cases))]
    [Trait("Suite", "Engine")]
    public Task Scenario_passes(string scenarioId)
        => _fx.RunAsync("engine", scenarioId);
}
