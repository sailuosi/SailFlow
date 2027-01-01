using sailflow.events;

namespace sailflow.hooks
{
    /// <summary>Gate / Hook / Notifier 注册过滤与模式选项。</summary>
    public sealed class HookRegistrationOptions
    {
        /// <summary>
        /// 获取或设置 Match。
        /// </summary>
        public HookMatch Match { get; set; } = HookMatch.Whitelist;
        /// <summary>
        /// 获取或设置 ProcessCodes。
        /// </summary>
        public string[] ProcessCodes { get; set; }
        /// <summary>
        /// 获取或设置 ProcessIds。
        /// </summary>
        public string[] ProcessIds { get; set; }
        /// <summary>
        /// 获取或设置 ActivityCodes。
        /// </summary>
        public string[] ActivityCodes { get; set; }
        /// <summary>
        /// 获取或设置 Events。
        /// </summary>
        public EventFireTypeEnum[] Events { get; set; }
        /// <summary>
        /// 获取或设置 TaskKinds。
        /// </summary>
        public TaskNotifyKind[] TaskKinds { get; set; }
        /// <summary>抄送 Notifier 专用；未配则不推送。</summary>
        public CopytoNotifyKind[] CopytoKinds { get; set; }
        /// <summary>
        /// 执行模式；默认 <see cref="HookMode.AsyncOutbox"/>。
        /// 设为 <see cref="HookMode.Sync"/> 前必读该枚举上的同事务自锁警示：须用 <c>ctx.Kit</c>，禁止另开引擎连接。
        /// <c>OnTransactionCommitted</c> / <c>OnTransactionFailed</c> 必须 Sync（BestEffort）；配 AsyncOutbox 会被跳过。
        /// </summary>
        public HookMode Mode { get; set; } = HookMode.AsyncOutbox;
        /// <summary>
        /// 获取或设置 Order。
        /// </summary>
        public int Order { get; set; }

        /// <summary>
        /// 按实例 BizChannel（FormCode）过滤；空=不限。
        /// Gate / Hook / Notifier / CreateHook 同源语义。
        /// </summary>
        public string[] BizChannels { get; set; }

        /// <summary>按实例 BizType 过滤；空=不限。与 <see cref="BizChannels"/> 同为 AND。</summary>
        public string[] BizTypes { get; set; }

        /// <summary>按定义 BPMN <c>sf:groupCode</c> 过滤；空=不限。不落实例表。</summary>
        public string[] GroupCodes { get; set; }

        /// <summary>按定义 <c>ProcessEntity.AppType</c> 过滤；空=不限。不落实例表。</summary>
        public string[] AppTypes { get; set; }

        /// <summary>
        /// Notifier 专用：Outbox Drain 认领后的进程内限流。null 表示直调 <c>NotifyAsync</c>。
        /// Gate / Hook 忽略此字段。
        /// </summary>
        public NotifyThrottleOptions InProcessThrottle { get; set; }

        /// <summary>
        /// Sync Hook 软超时（毫秒）。null=走钩子实例或全局回退；
        /// 有值时优先于 <see cref="FlowHookBase.TimeoutMs"/> / <see cref="FlowCapabilityOptions.SyncHookTimeoutMs"/>。
        /// </summary>
        public int? TimeoutMs { get; set; }

        /// <summary>
        /// 中文显示名覆盖；null 则取 Handler.<c>Title</c>。
        /// </summary>
        public string Title { get; set; }
    }
}
