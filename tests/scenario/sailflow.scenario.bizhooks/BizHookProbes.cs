using sailflow.events;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.scenario.core.Hooks;

namespace sailflow.scenario.bizhooks;

public static class BizHookProbes
{
    /// <summary>
    /// 注册 Sync 探针：Started / Completed(OnFinish) / Rejected。
    /// 逻辑名：ProcessStatus、OnFinish。
    /// </summary>
    public static void Register(ISailCollection services, HookLedger ledger)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(ledger);

        services.AddHook(
            new ProbeFlowHook("ProcessStatus", ledger, StatusPayload),
            o =>
            {
                o.Match = HookMatch.All;
                o.Mode = HookMode.Sync;
                o.Events =
                [
                    EventFireTypeEnum.OnProcessStarted,
                    EventFireTypeEnum.OnProcessCompleted,
                    EventFireTypeEnum.OnProcessRejected
                ];
            });

        services.AddHook(
            new ProbeFlowHook("OnFinish", ledger, ctx => new Dictionary<string, string>
            {
                ["event"] = ctx.EventType.ToString()
            }),
            o =>
            {
                o.Match = HookMatch.All;
                o.Mode = HookMode.Sync;
                o.Events = [EventFireTypeEnum.OnProcessCompleted];
            });
    }

    static IReadOnlyDictionary<string, string> StatusPayload(FlowHookContext ctx)
    {
        var status = ctx.EventType switch
        {
            EventFireTypeEnum.OnProcessStarted => "started",
            EventFireTypeEnum.OnProcessCompleted => "completed",
            EventFireTypeEnum.OnProcessRejected => "rejected",
            _ => ctx.EventType.ToString()
        };
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["status"] = status,
            ["event"] = ctx.EventType.ToString()
        };
    }
}
