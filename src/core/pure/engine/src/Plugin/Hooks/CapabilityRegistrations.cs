using System;
using System.Threading;
using System.Threading.Tasks;
using sailflow.events;

namespace sailflow.hooks
{
    /// <summary>发送前 Gate 的一条注册（匹配范围与处理器）。</summary>
    public sealed class GateRegistration
    {
        /// <summary>
        /// 获取或设置 Name。
        /// </summary>
        public string Name { get; init; }
        /// <summary>中文显示名（日志）。</summary>
        public string Title { get; init; }
        /// <summary>
        /// 获取或设置 Order。
        /// </summary>
        public int Order { get; init; }
        /// <summary>
        /// 获取或设置 Match。
        /// </summary>
        public HookMatch Match { get; init; }
        /// <summary>
        /// 获取或设置 ProcessCodes。
        /// </summary>
        public string[] ProcessCodes { get; init; }
        /// <summary>
        /// 获取或设置 ProcessIds。
        /// </summary>
        public string[] ProcessIds { get; init; }
        /// <summary>
        /// 获取或设置 ActivityCodes。
        /// </summary>
        public string[] ActivityCodes { get; init; }
        /// <summary>
        /// 获取或设置 Handler。
        /// </summary>
        public IFlowGate Handler { get; init; }
    }

    /// <summary>流转 Hook 的一条注册（事件、模式与处理器）。</summary>
    public sealed class HookRegistration
    {
        /// <summary>
        /// 获取或设置 Name。
        /// </summary>
        public string Name { get; init; }
        /// <summary>中文显示名（日志）。</summary>
        public string Title { get; init; }
        /// <summary>
        /// 获取或设置 Order。
        /// </summary>
        public int Order { get; init; }
        /// <summary>
        /// 获取或设置 Match。
        /// </summary>
        public HookMatch Match { get; init; }
        /// <summary>
        /// 获取或设置 ProcessCodes。
        /// </summary>
        public string[] ProcessCodes { get; init; }
        /// <summary>
        /// 获取或设置 ProcessIds。
        /// </summary>
        public string[] ProcessIds { get; init; }
        /// <summary>
        /// 获取或设置 ActivityCodes。
        /// </summary>
        public string[] ActivityCodes { get; init; }
        /// <summary>
        /// 获取或设置 Events。
        /// </summary>
        public EventFireTypeEnum[] Events { get; init; }
        /// <summary>
        /// 获取或设置 Mode。
        /// </summary>
        public HookMode Mode { get; init; }
        /// <summary>
        /// 获取或设置 Handler。
        /// </summary>
        public IFlowHook Handler { get; init; }

        /// <summary>注册级超时覆盖；null 则走 Handler/<see cref="FlowCapabilityOptions"/>。</summary>
        public int? TimeoutMs { get; init; }
    }

    /// <summary>待办 Notifier 的一条注册（任务种类、模式与处理器）。</summary>
    public sealed class NotifierRegistration
    {
        /// <summary>
        /// 获取或设置 Name。
        /// </summary>
        public string Name { get; init; }
        /// <summary>中文显示名（日志）。</summary>
        public string Title { get; init; }
        /// <summary>
        /// 获取或设置 Order。
        /// </summary>
        public int Order { get; init; }
        /// <summary>
        /// 获取或设置 Match。
        /// </summary>
        public HookMatch Match { get; init; }
        /// <summary>
        /// 获取或设置 ProcessCodes。
        /// </summary>
        public string[] ProcessCodes { get; init; }
        /// <summary>
        /// 获取或设置 ProcessIds。
        /// </summary>
        public string[] ProcessIds { get; init; }
        /// <summary>
        /// 获取或设置 ActivityCodes。
        /// </summary>
        public string[] ActivityCodes { get; init; }
        /// <summary>
        /// 获取或设置 TaskKinds。
        /// </summary>
        public TaskNotifyKind[] TaskKinds { get; init; }
        /// <summary>
        /// 获取或设置 Mode。
        /// </summary>
        public HookMode Mode { get; init; }
        /// <summary>
        /// 获取或设置 Handler。
        /// </summary>
        public ITaskNotifier Handler { get; init; }

        /// <summary>Outbox 消费侧进程内限流；null 则 Drain 直调 Handler。</summary>
        public NotifyThrottleOptions InProcessThrottle { get; init; }
    }

    /// <summary>抄送 Notifier 的一条注册（抄送种类、模式与处理器）。</summary>
    public sealed class CopytoNotifierRegistration
    {
        /// <summary>
        /// 获取或设置 Name。
        /// </summary>
        public string Name { get; init; }
        /// <summary>中文显示名（日志）。</summary>
        public string Title { get; init; }
        /// <summary>
        /// 获取或设置 Order。
        /// </summary>
        public int Order { get; init; }
        /// <summary>
        /// 获取或设置 Match。
        /// </summary>
        public HookMatch Match { get; init; }
        /// <summary>
        /// 获取或设置 ProcessCodes。
        /// </summary>
        public string[] ProcessCodes { get; init; }
        /// <summary>
        /// 获取或设置 ProcessIds。
        /// </summary>
        public string[] ProcessIds { get; init; }
        /// <summary>
        /// 获取或设置 CopytoKinds。
        /// </summary>
        public CopytoNotifyKind[] CopytoKinds { get; init; }
        /// <summary>
        /// 获取或设置 Mode。
        /// </summary>
        public HookMode Mode { get; init; }
        /// <summary>
        /// 获取或设置 Handler。
        /// </summary>
        public ICopytoNotifier Handler { get; init; }
    }

    /// <summary>流程实例创建 Hook 的一条注册（业务通道、类型与处理器）。</summary>
    public sealed class ProcessInstanceCreateHookRegistration
    {
        /// <summary>
        /// 获取或设置 Name。
        /// </summary>
        public string Name { get; init; }
        /// <summary>中文显示名（日志）。</summary>
        public string Title { get; init; }
        /// <summary>
        /// 获取或设置 Order。
        /// </summary>
        public int Order { get; init; }
        /// <summary>
        /// 获取或设置 Match。
        /// </summary>
        public HookMatch Match { get; init; }
        /// <summary>
        /// 获取或设置 ProcessCodes。
        /// </summary>
        public string[] ProcessCodes { get; init; }
        /// <summary>
        /// 获取或设置 ProcessIds。
        /// </summary>
        public string[] ProcessIds { get; init; }
        /// <summary>
        /// 获取或设置 BizChannels。
        /// </summary>
        public string[] BizChannels { get; init; }
        /// <summary>
        /// 获取或设置 BizTypes。
        /// </summary>
        public string[] BizTypes { get; init; }
        /// <summary>
        /// 获取或设置 Handler。
        /// </summary>
        public IProcessInstanceCreateHook Handler { get; init; }

        /// <summary>注册级超时覆盖；null 则走 Handler/<see cref="FlowCapabilityOptions"/>。</summary>
        public int? TimeoutMs { get; init; }
    }

    internal sealed class DelegateFlowGate : IFlowGate
    {
        private readonly Func<FlowHookContext, HookResult> _validate;

        public DelegateFlowGate(string name, Func<FlowHookContext, HookResult> validate, string title = null)
        {
            Name = name;
            Title = title;
            _validate = validate ?? throw new ArgumentNullException(nameof(validate));
        }

        public string Name { get; }
        public string Title { get; }
        public HookResult Validate(FlowHookContext ctx) => _validate(ctx);
    }

    internal sealed class DelegateFlowHook : FlowHookBase
    {
        private readonly Action<FlowHookContext> _handle;

        public DelegateFlowHook(string name, Action<FlowHookContext> handle, int? timeoutMs = null, string title = null)
        {
            Name = name;
            Title = title;
            _handle = handle ?? throw new ArgumentNullException(nameof(handle));
            if (timeoutMs.HasValue)
                TimeoutMs = timeoutMs.Value;
        }

        public override string Name { get; }
        public override string Title { get; }
        public override void Handle(FlowHookContext ctx) => _handle(ctx);
    }

    internal sealed class DelegateTaskNotifier : ITaskNotifier
    {
        private readonly Func<TaskNotifyContext, CancellationToken, Task> _notify;

        public DelegateTaskNotifier(
            string name,
            Func<TaskNotifyContext, CancellationToken, Task> notify,
            string title = null)
        {
            Name = name;
            Title = title;
            _notify = notify ?? throw new ArgumentNullException(nameof(notify));
        }

        public string Name { get; }
        public string Title { get; }
        public Task NotifyAsync(TaskNotifyContext ctx, CancellationToken ct) => _notify(ctx, ct);
    }

    internal sealed class DelegateCopytoNotifier : ICopytoNotifier
    {
        private readonly Func<CopytoNotifyContext, CancellationToken, Task> _notify;

        public DelegateCopytoNotifier(
            string name,
            Func<CopytoNotifyContext, CancellationToken, Task> notify,
            string title = null)
        {
            Name = name;
            Title = title;
            _notify = notify ?? throw new ArgumentNullException(nameof(notify));
        }

        public string Name { get; }
        public string Title { get; }
        public Task NotifyAsync(CopytoNotifyContext ctx, CancellationToken ct) => _notify(ctx, ct);
    }

    internal sealed class DelegateProcessInstanceCreateHook : ProcessInstanceCreateHookBase
    {
        private readonly Action<ProcessInstanceCreateContext> _handle;

        public DelegateProcessInstanceCreateHook(
            string name,
            Action<ProcessInstanceCreateContext> handle,
            int? timeoutMs = null,
            string title = null)
        {
            Name = name;
            Title = title;
            _handle = handle ?? throw new ArgumentNullException(nameof(handle));
            if (timeoutMs.HasValue)
                TimeoutMs = timeoutMs.Value;
        }

        public override string Name { get; }
        public override string Title { get; }
        public override void OnCreating(ProcessInstanceCreateContext ctx) => _handle(ctx);
    }
}
