namespace sailflow.hosting;
/// <summary>
/// 已约定的能力名（<see cref="SailFeatureDescriptor.Name"/> / <see cref="SailFeatureDescriptor.DependsOn"/>）。
/// 新增 UseXxx 时优先复用常量，避免拼写漂移。
/// </summary>
public static class SailFeatureNames
{
    public const string Database = "database";
    public const string Json = "json";
    public const string MessageQueue = "message-queue";
    public const string Assignee = "assignee";
    public const string JoinPolicies = "join-policies";
    public const string NextStepRoute = "next-step-route";
    /// <summary>pure 默认扩展总包（sailflow.runtime · UseSailRuntimeDefaults）。</summary>
    public const string SailRuntimeDefaults = "sail.runtime.defaults";
    public const string FlowGate = "flow-gate";
    public const string FlowHook = "flow-hook";
    public const string ProcessInstanceCreateHook = "process-instance-create-hook";
    public const string TaskNotifier = "task-notifier";
    public const string CopytoNotifier = "copyto-notifier";
    public const string HookOutboxDrain = "HookOutboxDrain";
    public const string HookOutboxDrainAutoStart = "HookOutboxDrain.AutoStart";
    public const string InstanceLockCleaner = "InstanceLockCleaner";
    public const string Form = "Form";
    public const string Resource = "Resource";
    public const string Localize = "Localize";
    public const string Schema = "Schema";
    public const string SailData = "sail.data";
    public const string ImmediateArchive = "sail.lifecycle.archive.immediate";
    public const string RabbitMq = "sailflow.msg.RabbitMq";
    public const string DefaultTaskMail = "sailflow.msg.DefaultMail";
    /// <summary>ext/msg 控制台运行时日志（ISailLogger）。</summary>
    public const string ConsoleSailLog = "sailflow.msg.ConsoleSailLog";
    public const string BizAssigneeSamples = "biz-assignee-samples";
}
