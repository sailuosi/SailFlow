using sailflow.hooks;
using sailflow.scenario.core.Hooks;

namespace sailflow.scenario.bizhooks;

/// <summary>Gate 探针：对指定 ActivityCode 且 Start 拒绝。</summary>
public sealed class ProbeActivityGate : IFlowGate
{
    readonly HookLedger _ledger;
    readonly string _activityCode;
    readonly string _code;
    readonly string? _processId;

    public ProbeActivityGate(string name, HookLedger ledger, string activityCode, string rejectCode, string? processId = null)
    {
        Name = name;
        _ledger = ledger;
        _activityCode = activityCode;
        _code = rejectCode;
        _processId = processId;
    }

    public string Name { get; }

    public HookResult Validate(FlowHookContext ctx)
    {
        var processOk = string.IsNullOrWhiteSpace(_processId)
                        || string.Equals(ctx.ProcessId, _processId, StringComparison.OrdinalIgnoreCase);
        var blocked = processOk
                      && ctx.Operation == FlowOperation.Start
                      && (string.Equals(ctx.ActivityCode, _activityCode, StringComparison.OrdinalIgnoreCase)
                          || string.Equals(ctx.ActivityId, _activityCode, StringComparison.OrdinalIgnoreCase));
        _ledger.Append(
            Name,
            ctx.EventType.ToString(),
            ctx.ProcessInstanceId,
            new Dictionary<string, string>
            {
                ["blocked"] = blocked ? "1" : "0",
                ["activityCode"] = ctx.ActivityCode ?? "",
                ["activityId"] = ctx.ActivityId ?? "",
                ["operation"] = ctx.Operation.ToString()
            });
        return blocked
            ? HookResult.Reject("scenario gate blocked subprocess start", _code)
            : HookResult.Ok();
    }
}
