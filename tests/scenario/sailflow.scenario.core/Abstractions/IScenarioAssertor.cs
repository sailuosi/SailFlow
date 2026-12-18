using sailflow.scenario.core.Model;
using sailflow.scenario.core.Pipeline;
using sailflow.scenario.core.Reporting;

namespace sailflow.scenario.core.Abstractions;

public interface IScenarioAssertor
{
    IReadOnlyList<AssertFailure> Assert(ScenarioExpect expect, ScenarioSnapshot snapshot);
}
