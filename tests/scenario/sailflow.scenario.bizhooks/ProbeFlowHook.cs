using sailflow.events;
using sailflow.hooks;
using sailflow.scenario.core.Hooks;

namespace sailflow.scenario.bizhooks;

/// <summary>Sync 探针：只写内存账本，不访问引擎库。</summary>
public sealed class ProbeFlowHook : IFlowHook
{
    readonly HookLedger _ledger;
    readonly string _logicalName;
    readonly Func<FlowHookContext, IReadOnlyDictionary<string, string>?>? _payload;

    public ProbeFlowHook(
        string name,
        HookLedger ledger,
        Func<FlowHookContext, IReadOnlyDictionary<string, string>?>? payload = null)
    {
        Name = name;
        _logicalName = name;
        _ledger = ledger;
        _payload = payload;
    }

    public string Name { get; }

    public void Handle(FlowHookContext ctx)
    {
        _ledger.Append(
            _logicalName,
            ctx.EventType.ToString(),
            ctx.ProcessInstanceId,
            _payload?.Invoke(ctx));
    }
}
