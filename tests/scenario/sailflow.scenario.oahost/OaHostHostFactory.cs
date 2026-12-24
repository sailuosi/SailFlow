using sailflow.scenario.core.Abstractions;
using sailflow.scenario.engine;

namespace sailflow.scenario.oahost;

public static class OaHostHostFactory
{
    public static (OaHostScenarioHost Host, IScenarioAssertor Assertor) Create()
        => (new OaHostScenarioHost(), new EngineTableAssertor());
}
