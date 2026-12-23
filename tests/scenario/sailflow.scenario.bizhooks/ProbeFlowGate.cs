using sailflow.hooks;
using sailflow.scenario.core.Hooks;

namespace sailflow.scenario.bizhooks;

/// <summary>Gate 探针：对指定 ProcessId 拒绝，并写账本。</summary>
public sealed class ProbeFlowGate : IFlowGate
{
    readonly HookLedger _ledger;
    readonly HashSet<string> _blockProcessIds;

    public ProbeFlowGate(string name, HookLedger ledger, IEnumerable<string> blockProcessIds)
    {
        Name = name;
        _ledger = ledger;
        _blockProcessIds = new HashSet<string>(blockProcessIds, StringComparer.OrdinalIgnoreCase);
    }

    public string Name { get; }

    public HookResult Validate(FlowHookContext ctx)
    {
        var blocked = !string.IsNullOrWhiteSpace(ctx.ProcessId)
                      && _blockProcessIds.Contains(ctx.ProcessId);
        _ledger.Append(
            Name,
            ctx.EventType.ToString(),
            ctx.ProcessInstanceId,
            new Dictionary<string, string>
            {
                ["blocked"] = blocked ? "1" : "0",
                ["processId"] = ctx.ProcessId ?? "",
                ["processCode"] = ctx.ProcessCode ?? "",
                ["kit"] = ctx.Kit != null ? "1" : "0",
                ["signId"] = ctx.SignId ?? "",
                ["operation"] = ctx.Operation.ToString()
            });
        return blocked
            ? HookResult.Reject("scenario gate blocked start", "H03_BLOCK")
            : HookResult.Ok();
    }
}
