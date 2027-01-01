using sailflow.biz.Hosting;
using sailflow.scenario.core.Abstractions;
using sailflow.scenario.core.Hooks;
using sailflow.scenario.engine;

namespace sailflow.scenario.bizhooks;

public static class BizHooksHostFactory
{
    public static (EngineScenarioHost Host, IScenarioAssertor Assertor, HookLedger Ledger) Create()
    {
        var ledger = new HookLedger();
        var host = new EngineScenarioHost
        {
            ConfigureServicesExtra = s => BizHookProbes.Register(s, ledger),
            OnClientReady = client => client.useApprovalBusiness(BizHookProbes.ApprovalHandlers(ledger)),
            OnScenarioBegin = () => ledger.Clear(),
            OnPackageReady = pkg => ledger.SuppressNotifier = pkg.Options.SuppressNotifier
        };
        IScenarioAssertor assertor = new CompositeAssertor(
            new EngineTableAssertor(),
            new HookExpectAssertor(ledger));
        return (host, assertor, ledger);
    }
}
