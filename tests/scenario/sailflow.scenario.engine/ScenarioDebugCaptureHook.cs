using sailflow.events;
using sailflow.hooks;
using sailflow.hosting;
using sailflow.msg.Notify;

namespace sailflow.scenario.engine;

/// <summary>场景套件调试钩子：对齐 OA/bidai SailDebugConsoleHook，写入 <see cref="ScenarioLogCapture"/>。</summary>
public sealed class ScenarioDebugCaptureHook : FlowHookBase
{
    readonly ScenarioLogCapture _log;

    public ScenarioDebugCaptureHook(ScenarioLogCapture log) =>
        _log = log ?? throw new ArgumentNullException(nameof(log));

    public override string Name => "scenario.debug.capture.hook";
    public override string Title => "场景调试钩子";

    public override void Handle(FlowHookContext ctx)
    {
        if (ctx is null) return;
        var path = $"钩子 · {ctx.EventType}";
        var expected = $"操作 {ctx.Operation} · 节点 {NullDash(ctx.ActivityCode)} ({NullDash(ctx.ActivityId)})";
        var actual =
            $"实例 {NullDash(ctx.ProcessInstanceId)} · 待办 {NullDash(ctx.TaskId)} · 办理人 {NullDash(ctx.SignName)} ({NullDash(ctx.SignId)}) · 流程 {NullDash(ctx.ProcessCode)}/{NullDash(ctx.Version)}";
        if (ctx.FissionChanges != null)
            actual += $" fissionHook:{ctx.EventType}:items={ctx.FissionChanges.Count}:kit={ctx.Kit != null}";
        _log.AddTrace(path, expected, actual);
        if (ctx.EventType is EventFireTypeEnum.OnProcessCanceled or EventFireTypeEnum.OnProcessDiscarded
            or EventFireTypeEnum.OnProcessTerminated)
        {
            _log.Append($"lifecycle:{ctx.EventType}:{ctx.ProcessInstanceId}");
            if (!string.IsNullOrEmpty(_log.FailLifecycleInstance)
                && string.Equals(ctx.ProcessInstanceId, _log.FailLifecycleInstance, StringComparison.OrdinalIgnoreCase))
            {
                ctx.RequireKit(Name);
                _log.Append($"audit:abort-sync-{ctx.EventType}");
                throw new InvalidOperationException("Injected lifecycle hook failure");
            }
        }
        if (ctx.EventType == EventFireTypeEnum.OnFissionSplit
            && !string.IsNullOrEmpty(_log.FailSplitInstance)
            && string.Equals(ctx.ProcessInstanceId, _log.FailSplitInstance, StringComparison.OrdinalIgnoreCase))
        {
            ctx.RequireKit(Name);
            _log.Append("audit:abort-sync-split");
            throw new InvalidOperationException("Injected failure after fission split");
        }
    }

    static string NullDash(string? s) => string.IsNullOrWhiteSpace(s) ? "—" : s.Trim();
}

/// <summary>场景套件调试 Notifier：对齐 OA SailDebugConsoleNotifier。</summary>
public sealed class ScenarioDebugCaptureNotifier : TaskNotifyChannelBase
{
    readonly ScenarioLogCapture _log;

    public ScenarioDebugCaptureNotifier(ScenarioLogCapture log) =>
        _log = log ?? throw new ArgumentNullException(nameof(log));

    public override string Name => "scenario.debug.capture.notifier";
    public override string Title => "场景调试通知";
    protected override bool RethrowFailures => false;

    protected override Task SendCoreAsync(TaskNotifyContext ctx, CancellationToken ct)
    {
        if (ctx is null) return Task.CompletedTask;
        var path = $"通知 · {KindLabel(ctx.Kind)}";
        var expected = $"节点 {NullDash(ctx.ActivityCode)} ({NullDash(ctx.ActivityId)})";
        var actual =
            $"实例 {NullDash(ctx.ProcessInstanceId)} · 待办 {NullDash(ctx.TaskId)} · 办理人 {NullDash(ctx.SignName)} ({NullDash(ctx.SignId)}) · 流程 {NullDash(ctx.ProcessCode)}/{NullDash(ctx.Version)}";
        _log.AddTrace(path, expected, actual);
        return Task.CompletedTask;
    }

    static string KindLabel(TaskNotifyKind kind) => kind switch
    {
        TaskNotifyKind.Created => "创建",
        TaskNotifyKind.Completed => "完成",
        TaskNotifyKind.Cancelled => "取消",
        TaskNotifyKind.Entrusted => "委托",
        TaskNotifyKind.Urged => "催办",
        TaskNotifyKind.Reopened => "重开",
        _ => kind.ToString()
    };

    static string NullDash(string? s) => string.IsNullOrWhiteSpace(s) ? "—" : s.Trim();
}

/// <summary>注册场景调试 Hook + Notifier（与 OA UseDebugConsoleHook 事件集对齐）。</summary>
public static class ScenarioDebugCaptureExtensions
{
    static readonly EventFireTypeEnum[] DebugHookEvents =
    [
        EventFireTypeEnum.OnProcessStarted,
        EventFireTypeEnum.OnProcessContinued,
        EventFireTypeEnum.OnProcessCompleted,
        EventFireTypeEnum.OnProcessRejected,
        EventFireTypeEnum.OnProcessSendBacked,
        EventFireTypeEnum.OnProcessWithdrawn,
        EventFireTypeEnum.OnProcessResent,
        EventFireTypeEnum.OnProcessRevised,
        EventFireTypeEnum.OnProcessReversed,
        EventFireTypeEnum.OnItemConsent,
        EventFireTypeEnum.OnItemBackToModify,
        EventFireTypeEnum.OnItemRejected,
        EventFireTypeEnum.OnItemReleased,
        EventFireTypeEnum.OnFissionSplit,
        EventFireTypeEnum.OnProcessCanceled,
        EventFireTypeEnum.OnProcessDiscarded,
        EventFireTypeEnum.OnProcessTerminated,
        EventFireTypeEnum.OnProcessClosed,
        EventFireTypeEnum.OnProcessJumped,
        EventFireTypeEnum.OnProcessSignForwarded,
        EventFireTypeEnum.OnTaskCreated,
        EventFireTypeEnum.OnTaskCompleted,
        EventFireTypeEnum.OnTaskReopened,
        EventFireTypeEnum.OnTaskCancelled,
        EventFireTypeEnum.OnTaskEntrusted
    ];

    public static ISailCollection UseScenarioDebugCapture(this ISailCollection services, ScenarioLogCapture log)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(log);

        services.UseHookOutboxDrain(autoStart: false);
        services.AddHook(new ScenarioDebugCaptureHook(log), o =>
        {
            o.Match = HookMatch.All;
            o.Mode = HookMode.Sync;
            o.Events = DebugHookEvents;
        });
        services.AddNotifier(new ScenarioDebugCaptureNotifier(log), o =>
        {
            o.Match = HookMatch.All;
            o.Mode = HookMode.AsyncOutbox;
            o.TaskKinds =
            [
                TaskNotifyKind.Created,
                TaskNotifyKind.Completed,
                TaskNotifyKind.Cancelled,
                TaskNotifyKind.Entrusted,
                TaskNotifyKind.Urged,
                TaskNotifyKind.Reopened
            ];
        });
        return services;
    }
}
