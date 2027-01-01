namespace sailflow.hosting;
/// <summary>
/// 表示 SailBuilderKeys。
/// </summary>
public static class SailBuilderKeys
{
    /// <summary>
    /// DbFactory。
    /// </summary>
    public static readonly object DbFactory = new();
    /// <summary>
    /// Cache。
    /// </summary>
    public static readonly object Cache = new();
    /// <summary>引擎当前时间源 <see cref="ISailClock"/>。</summary>
    public static readonly object Clock = new();
    /// <summary>
    /// Config。
    /// </summary>
    public static readonly object Config = new();
    /// <summary>
    /// ConfigAction。
    /// </summary>
    public static readonly object ConfigAction = new();
    /// <summary>
    /// DataLifecycle。
    /// </summary>
    public static readonly object DataLifecycle = new();
    /// <summary>
    /// DataLifecycleAction。
    /// </summary>
    public static readonly object DataLifecycleAction = new();
    /// <summary>
    /// RuleEngines。
    /// </summary>
    public static readonly object RuleEngines = new();
    /// <summary>
    /// ActionMethods。
    /// </summary>
    public static readonly object ActionMethods = new();
    /// <summary>
    /// ScriptMethods。
    /// </summary>
    public static readonly object ScriptMethods = new();
    /// <summary>
    /// ServiceMethods。
    /// </summary>
    public static readonly object ServiceMethods = new();
    /// <summary>
    /// MessageQueue。
    /// </summary>
    public static readonly object MessageQueue = new();

    /// <summary>办理人管道 <c>IAssigneePipeline</c>（由 sailflow.assignee UseAssignees 挂载）。</summary>
    public static readonly object AssigneePipeline = new();
    /// <summary>下一跳节点计算管道 <c>INextStepRoutePipeline</c>（UseNextStepRoute）。</summary>
    public static readonly object NextStepRoute = new();
    /// <summary>表达式能力体 <c>IExpressionEngine</c>（UseExpressionEngine；后写覆盖）。</summary>
    public static readonly object ExpressionEngine = new();
    /// <summary>
    /// JsonSerializer。
    /// </summary>
    public static readonly object JsonSerializer = new();
    /// <summary>
    /// FormService。
    /// </summary>
    public static readonly object FormService = new();
    /// <summary>
    /// ResourceService。
    /// </summary>
    public static readonly object ResourceService = new();
    /// <summary>
    /// LocalizeMessages。
    /// </summary>
    public static readonly object LocalizeMessages = new();
    /// <summary>引擎文案语言 <see cref="sailflow.hub.Localize.LangTypeEnum"/>（UseLang）。</summary>
    public static readonly object Lang = new();
    /// <summary>
    /// FlowCapabilities。
    /// </summary>
    public static readonly object FlowCapabilities = new();
    /// <summary>批档通知硬化 Store（UseNotifyBatchStore）。</summary>
    public static readonly object NotifyBatchStore = new();
    /// <summary>
    /// HookOutboxDrain。
    /// </summary>
    public static readonly object HookOutboxDrain = new();
    /// <summary>
    /// InstanceLockCleaner。
    /// </summary>
    public static readonly object InstanceLockCleaner = new();

    /// <summary>A · 引擎四工厂（D2）。</summary>
    public static readonly object RuntimeFactory = new();
    /// <summary>
    /// MediatorFactory。
    /// </summary>
    public static readonly object MediatorFactory = new();
    /// <summary>
    /// ProcessModelFactory。
    /// </summary>
    public static readonly object ProcessModelFactory = new();
    /// <summary>
    /// ManagerFactory。
    /// </summary>
    public static readonly object ManagerFactory = new();

    /// <summary>发号 <see cref="SailIdBuilder"/>（UseSailIds）。</summary>
    public static readonly object SailIds = new();

    /// <summary>运行时日志最低级别 <see cref="sailflow.log.SailLogLevel"/>。</summary>
    public static readonly object LogLevel = new();

    /// <summary>运行时日志实现 <see cref="sailflow.log.ISailLogger"/>。</summary>
    public static readonly object Logger = new();
}
