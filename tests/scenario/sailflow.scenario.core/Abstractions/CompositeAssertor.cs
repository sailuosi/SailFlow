using sailflow.scenario.core.Model;
using sailflow.scenario.core.Pipeline;
using sailflow.scenario.core.Reporting;

namespace sailflow.scenario.core.Abstractions;

public sealed class CompositeAssertor : IScenarioAssertor
{
    readonly IScenarioAssertor[] _inner;

    public CompositeAssertor(params IScenarioAssertor[] inner)
        => _inner = inner ?? throw new ArgumentNullException(nameof(inner));

    public IReadOnlyList<AssertFailure> Assert(ScenarioExpect expect, ScenarioSnapshot snapshot)
    {
        var list = new List<AssertFailure>();
        foreach (var a in _inner)
            list.AddRange(a.Assert(expect, snapshot));
        return list;
    }
}
