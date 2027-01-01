namespace sailflow.hosting;
/// <summary>
/// 已约定的能力名（<see cref="SailFeatureDescriptor.Name"/> / <see cref="SailFeatureDescriptor.DependsOn"/>）。
/// 新增 UseXxx 时优先复用常量，避免拼写漂移。
/// </summary>
public static class SailFeatureNames
{
    /// <summary>
    /// Database。
    /// </summary>
    public const string Database = "database";
    /// <summary>
    /// Json。
    /// </summary>
    public const string Json = "json";
    /// <summary>
    /// MessageQueue。
    /// </summary>
    public const string MessageQueue = "message-queue";
    /// <summary>
    /// Assignee。
    /// </summary>
    public const string Assignee = "assignee";
    /// <summary>
    /// JoinPolicies。
    /// </summary>
    public const string JoinPolicies = "join-policies";
    /// <summary>
    /// NextStepRoute。
    /// </summary>
    public const string NextStepRoute = "next-step-route";
    /// <summary>表达式能力体（UseExpressionEngine / UseBizExpressions）。</summary>
    public const string ExpressionEngine = "expression-engine";
    /// <summary>pure 默认扩展总包（sailflow.runtime · UseSailRuntimeDefaults）。</summary>
    public const string SailRuntimeDefaults = "sail.runtime.defaults";
    /// <summary>
    /// FlowGate。
    /// </summary>
    public const string FlowGate = "flow-gate";
    /// <summary>
    /// FlowHook。
    /// </summary>
    public const string FlowHook = "flow-hook";
    /// <summary>
    /// ProcessInstanceCreateHook。
    /// </summary>
    public const string ProcessInstanceCreateHook = "process-instance-create-hook";
    /// <summary>
    /// TaskNotifier。
    /// </summary>
    public const string TaskNotifier = "task-notifier";
    /// <summary>动作批待办 Notifier（AddTasksNotifier / ITasksNotifier）。</summary>
    public const string TasksNotifier = "tasks-notifier";
    /// <summary>批档待办 Notifier（Client 池 / AddNotifys）。</summary>
    public const string TaskNotifys = "task-notifys";
    /// <summary>批档通知硬化 Store（UseNotifyBatchStore）。</summary>
    public const string NotifyBatchStore = "notify-batch-store";
    /// <summary>
    /// CopytoNotifier。
    /// </summary>
    public const string CopytoNotifier = "copyto-notifier";
    /// <summary>
    /// HookOutboxDrain。
    /// </summary>
    public const string HookOutboxDrain = "HookOutboxDrain";
    /// <summary>
    /// HookOutboxDrainAutoStart。
    /// </summary>
    public const string HookOutboxDrainAutoStart = "HookOutboxDrain.AutoStart";
    /// <summary>
    /// InstanceLockCleaner。
    /// </summary>
    public const string InstanceLockCleaner = "InstanceLockCleaner";
    /// <summary>
    /// Form。
    /// </summary>
    public const string Form = "Form";
    /// <summary>
    /// Resource。
    /// </summary>
    public const string Resource = "Resource";
    /// <summary>
    /// Localize。
    /// </summary>
    public const string Localize = "Localize";
    /// <summary>
    /// Schema。
    /// </summary>
    public const string Schema = "Schema";
    /// <summary>
    /// SailData。
    /// </summary>
    public const string SailData = "sail.data";
    /// <summary>
    /// ImmediateArchive。
    /// </summary>
    public const string ImmediateArchive = "sail.lifecycle.archive.immediate";
    /// <summary>
    /// RabbitMq。
    /// </summary>
    public const string RabbitMq = "sailflow.msg.RabbitMq";
    /// <summary>
    /// DefaultTaskMail。
    /// </summary>
    public const string DefaultTaskMail = "sailflow.msg.DefaultMail";
    /// <summary>ext/msg 控制台运行时日志（ISailLogger）。</summary>
    public const string ConsoleSailLog = "sailflow.msg.ConsoleSailLog";
    /// <summary>
    /// BizAssigneeSamples。
    /// </summary>
    public const string BizAssigneeSamples = "biz-assignee-samples";
}
