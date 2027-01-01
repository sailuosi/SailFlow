using System;
using System.Collections.Generic;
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
        /// <summary>按 BizChannel（FormCode）过滤；空=不限。</summary>
        public string[] BizChannels { get; init; }
        /// <summary>按 BizType 过滤；空=不限。</summary>
        public string[] BizTypes { get; init; }
        /// <summary>按定义 <c>sf:groupCode</c> 过滤；空=不限。</summary>
        public string[] GroupCodes { get; init; }
        /// <summary>按定义 AppType 过滤；空=不限。</summary>
        public string[] AppTypes { get; init; }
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
        /// <summary>按 BizChannel（FormCode）过滤；空=不限。</summary>
        public string[] BizChannels { get; init; }
        /// <summary>按 BizType 过滤；空=不限。</summary>
        public string[] BizTypes { get; init; }
        /// <summary>按定义 <c>sf:groupCode</c> 过滤；空=不限。</summary>
        public string[] GroupCodes { get; init; }
        /// <summary>按定义 AppType 过滤；空=不限。</summary>
        public string[] AppTypes { get; init; }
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
        /// <summary>按 BizChannel（FormCode）过滤；空=不限。</summary>
        public string[] BizChannels { get; init; }
        /// <summary>按 BizType 过滤；空=不限。</summary>
        public string[] BizTypes { get; init; }
        /// <summary>按定义 <c>sf:groupCode</c> 过滤；空=不限。</summary>
        public string[] GroupCodes { get; init; }
        /// <summary>按定义 AppType 过滤；空=不限。</summary>
        public string[] AppTypes { get; init; }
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

    /// <summary>动作批待办 Notifier 的一条注册（任务种类、模式与处理器）。</summary>
    public sealed class TasksNotifierRegistration
    {
        /// <summary>注册名。</summary>
        public string Name { get; init; }
        /// <summary>中文显示名（日志）。</summary>
        public string Title { get; init; }
        /// <summary>调度顺序。</summary>
        public int Order { get; init; }
        /// <summary>匹配模式。</summary>
        public HookMatch Match { get; init; }
        /// <summary>按流程编码过滤。</summary>
        public string[] ProcessCodes { get; init; }
        /// <summary>按流程 Id 过滤。</summary>
        public string[] ProcessIds { get; init; }
        /// <summary>按活动编码过滤。</summary>
        public string[] ActivityCodes { get; init; }
        /// <summary>按 BizChannel（FormCode）过滤；空=不限。</summary>
        public string[] BizChannels { get; init; }
        /// <summary>按 BizType 过滤；空=不限。</summary>
        public string[] BizTypes { get; init; }
        /// <summary>按定义 <c>sf:groupCode</c> 过滤；空=不限。</summary>
        public string[] GroupCodes { get; init; }
        /// <summary>按定义 AppType 过滤；空=不限。</summary>
        public string[] AppTypes { get; init; }
        /// <summary>须声明 TaskKinds；未配则不推送。</summary>
        public TaskNotifyKind[] TaskKinds { get; init; }
        /// <summary>执行模式；强制 AsyncOutbox。</summary>
        public HookMode Mode { get; init; }
        /// <summary>动作批处理器。</summary>
        public ITasksNotifier Handler { get; init; }
        /// <summary>Outbox 消费侧进程内限流；null 则 Drain 直调 Handler。</summary>
        public NotifyThrottleOptions InProcessThrottle { get; init; }
        /// <summary>若由单条 <see cref="ITaskNotifier"/> 适配而来，保留原处理器供逐条 Drain。</summary>
        public ITaskNotifier SingleHandler { get; init; }
    }

    /// <summary>批档待办 Notifier 的一条注册（任务种类、池参数与处理器）。</summary>
    public sealed class BatchNotifierRegistration
    {
        /// <summary>注册名。</summary>
        public string Name { get; init; }

        /// <summary>中文显示名（日志）。</summary>
        public string Title { get; init; }

        /// <summary>调度顺序。</summary>
        public int Order { get; init; }

        /// <summary>匹配模式。</summary>
        public HookMatch Match { get; init; }

        /// <summary>按流程编码过滤。</summary>
        public string[] ProcessCodes { get; init; }

        /// <summary>按流程 Id 过滤。</summary>
        public string[] ProcessIds { get; init; }

        /// <summary>按活动编码过滤。</summary>
        public string[] ActivityCodes { get; init; }

        /// <summary>按 BizChannel（FormCode）过滤；空=不限。</summary>
        public string[] BizChannels { get; init; }

        /// <summary>按 BizType 过滤；空=不限。</summary>
        public string[] BizTypes { get; init; }

        /// <summary>按定义 <c>sf:groupCode</c> 过滤；空=不限。</summary>
        public string[] GroupCodes { get; init; }

        /// <summary>按定义 AppType 过滤；空=不限。</summary>
        public string[] AppTypes { get; init; }

        /// <summary>任务种类；未配则不推送。</summary>
        public TaskNotifyKind[] TaskKinds { get; init; }

        /// <summary>批档处理器。</summary>
        public ITaskNotifys Handler { get; init; }

        /// <summary>池参数（FlushSize / Idle / Capacity / MaxInFlight）。</summary>
        public NotifyBatchOptions Options { get; init; }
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
        /// <summary>按 BizChannel（FormCode）过滤；空=不限。</summary>
        public string[] BizChannels { get; init; }
        /// <summary>按 BizType 过滤；空=不限。</summary>
        public string[] BizTypes { get; init; }
        /// <summary>按定义 <c>sf:groupCode</c> 过滤；空=不限。</summary>
        public string[] GroupCodes { get; init; }
        /// <summary>按定义 AppType 过滤；空=不限。</summary>
        public string[] AppTypes { get; init; }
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
        /// <summary>按定义 <c>sf:groupCode</c> 过滤；空=不限。</summary>
        public string[] GroupCodes { get; init; }
        /// <summary>按定义 AppType 过滤；空=不限。</summary>
        public string[] AppTypes { get; init; }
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

    /// <summary>把单条 <see cref="ITaskNotifier"/> 适配成动作批接口；Drain 对旧通道仍逐条回调。</summary>
    internal sealed class SingleTaskNotifierAdapter : ITasksNotifier
    {
        public SingleTaskNotifierAdapter(ITaskNotifier inner)
        {
            Inner = inner ?? throw new ArgumentNullException(nameof(inner));
        }

        public ITaskNotifier Inner { get; }
        public string Name => Inner.Name;
        public string Title => Inner.Title;

        public async Task NotifyAsync(TasksNotifyContext ctx, CancellationToken ct)
        {
            if (ctx?.Items == null)
                return;
            foreach (var item in ctx.Items)
            {
                if (item == null)
                    continue;
                await Inner.NotifyAsync(item, ct).ConfigureAwait(false);
            }
        }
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

    internal sealed class DelegateTasksNotifier : ITasksNotifier
    {
        private readonly Func<TasksNotifyContext, CancellationToken, Task> _notify;

        public DelegateTasksNotifier(
            string name,
            Func<TasksNotifyContext, CancellationToken, Task> notify,
            string title = null)
        {
            Name = name;
            Title = title;
            _notify = notify ?? throw new ArgumentNullException(nameof(notify));
        }

        public string Name { get; }
        public string Title { get; }
        public Task NotifyAsync(TasksNotifyContext ctx, CancellationToken ct) => _notify(ctx, ct);
    }

    internal sealed class DelegateTaskNotifys : ITaskNotifys
    {
        private readonly Func<List<TaskNotifyContext>, CancellationToken, Task<NotifyResult>> _notify;

        public DelegateTaskNotifys(
            string name,
            Func<List<TaskNotifyContext>, CancellationToken, Task<NotifyResult>> notify,
            string title = null)
        {
            Name = name;
            Title = title;
            _notify = notify ?? throw new ArgumentNullException(nameof(notify));
        }

        public string Name { get; }
        public string Title { get; }

        public Task<NotifyResult> NotifyAsync(List<TaskNotifyContext> items, CancellationToken ct) =>
            _notify(items, ct);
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
