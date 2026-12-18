using Xunit;

namespace sailflow.scenario.tests;

[Collection(ScenarioSuiteCollection.Name)]
public sealed class BizHooksScenarioTests
{
    readonly ScenarioSuiteFixture _fx;

    public BizHooksScenarioTests(ScenarioSuiteFixture fx) => _fx = fx;

    public static IEnumerable<object[]> Cases() => ScenarioSuiteFixture.ListIds("bizhooks");

    [Theory]
    [MemberData(nameof(Cases))]
    [Trait("Suite", "BizHooks")]
    public Task Scenario_passes(string scenarioId)
        => _fx.RunAsync("bizhooks", scenarioId);
}
