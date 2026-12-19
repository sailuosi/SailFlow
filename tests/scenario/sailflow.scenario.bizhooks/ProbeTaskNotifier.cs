using sailflow.hooks;
using sailflow.scenario.core.Hooks;

namespace sailflow.scenario.bizhooks;

/// <summary>待办 Notifier 探针：只写账本。</summary>
public sealed class ProbeTaskNotifier : ITaskNotifier
{
    readonly HookLedger _ledger;

    public ProbeTaskNotifier(string name, HookLedger ledger)
    {
        Name = name;
        _ledger = ledger;
    }

    public string Name { get; }

    public Task NotifyAsync(TaskNotifyContext ctx, CancellationToken ct)
    {
        _ = ct;
        if (_ledger.SuppressNotifier)
            return Task.CompletedTask;
        _ledger.Append(
            Name,
            ctx.Kind.ToString(),
            ctx.ProcessInstanceId,
            new Dictionary<string, string>
            {
                ["kind"] = ctx.Kind.ToString(),
                ["taskId"] = ctx.TaskId ?? ""
            });
        return Task.CompletedTask;
    }
}
