using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using mooSQL.data;
using sailflow.lanes;
using sailflow.assignee;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.ids;
using sailflow.log;
using sailflow.expr;
using sailflow.nextStep;
using sailflow.rules;
using sailflow.signal;
using sailflow.hub.Localize;

namespace sailflow.hosting;

/// <summary>
/// A · 流程运行根实例（对齐 BeeFlow Client 模式；每实例一套富功能/工厂）。
/// 具体 <see cref="DBInstance"/> 仅在应用宿主构建时注入，业务层通过 DI 获取本实例。
/// 数据访问终态约定：无事务用 <see cref="UseRunSQL"/>；有事务由上游灌入同一 <see cref="SQLBuilder"/>（begin/commit）。
/// 业务不持有 DBInstance，不依赖 DBExecutor。切片完成须符合约定，禁止中间态。详见 doc/slick/08。
/// 寿命立法见 doc/sail/dev/专题-对象生命周期与复用边界.md。
/// </summary>
public partial class SailClient
{
    /// <summary>
    /// 获取或设置 DBFactory。
    /// </summary>
    public SailDBFactory DBFactory { get; set; } = null!;

    /// <summary>
    /// 获取或设置 Dialect。
    /// </summary>
    public SailDialect Dialect { get; set; } = null!;

    /// <summary>
    /// 获取或设置 Config。
    /// </summary>
    public SailConfig Config { get; set; } = null!;

    /// <summary>
    /// 本地化文案（经 <c>UseLocalize()</c> 挂载；默认透传实现直接返回键名）。
    /// </summary>
    public ILocalizeMessages Messages { get; set; } = PassthroughLocalizeMessages.Instance;

    private ISooCache _cache;

    /// <summary>
    /// 进程缓存（对齐 mooSQL <c>MooClient.Cache</c> / <see cref="ISooCache"/>）。
    /// 未显式 <see cref="useCache"/> 时默认 <see cref="MemorySooCache"/>（System.Runtime.Caching）。
    /// </summary>
    public ISooCache Cache
    {
        get
        {
            if (_cache == null)
                _cache = CreateDefaultCache();
            return _cache;
        }
    }

    /// <summary>事件插槽便捷访问（与 <see cref="SailDialect.Event"/> 同源）。</summary>
    public ISailEventHub Event => Dialect?.Event
        ?? throw new InvalidOperationException("SailClient.Dialect.Event is not mounted.");

    /// <summary>时钟插槽便捷访问（与 <see cref="SailDialect.Clock"/> 同源；默认 UTC）。</summary>
    public ISailClock Clock => Dialect?.Clock
        ?? throw new InvalidOperationException("SailClient.Dialect.Clock is not mounted.");

    private ISailIdSource _ids;
    private ISailBpmnIdCodec _bpmnIds;

    /// <summary>A · Id 发号源（须 <c>UseSailIds</c> / runtime <c>UseSailRuntimeDefaults</c> 挂载）。</summary>
    public ISailIdSource Ids
    {
        get => _ids ?? throw new InvalidOperationException(
            "SailClient.Ids not mounted. Call UseSailRuntimeDefaults / UseSailIdDefaults / UseSailIds.");
        set => _ids = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>A · BPMN process@id codec（与 <see cref="Ids"/> 一同挂载）。</summary>
    public ISailBpmnIdCodec BpmnIds
    {
        get => _bpmnIds ?? throw new InvalidOperationException(
            "SailClient.BpmnIds not mounted. Call UseSailRuntimeDefaults / UseSailIdDefaults / UseSailIds.");
        set => _bpmnIds = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>是否已挂载发号源（EnsurePorts 注册 moo 前探测）。</summary>
    public ISailIdSource TryGetIds() => _ids;

    /// <summary>InitDb 是否将 sail.id 映为 Guid 列；默认跟 Source.IsGuidCompatible。</summary>
    public bool IdsGuidCompatibleColumns { get; set; } = true;

    /// <summary>
    /// 主库实例快捷访问（装配/诊断用）。业务 Manager 请优先 <see cref="UseRunSQL"/>，勿扩散持有 DBInstance。
    /// </summary>
    public DBInstance GetDB() => DBFactory.GetDB();

    /// <summary>运行库 SQLBuilder（每请求独立实例；无事务即取即用，有事务则 begin 后向下传递）。</summary>
    public SQLBuilder UseRunSQL() => DBFactory.useRunSQL();
    /// <summary>
    /// useClip。
    /// </summary>
    public SQLClip useClip() => DBFactory.GetDB().useClip();
    /// <summary>
    /// useRunClip。
    /// </summary>
    public SQLClip useRunClip() => DBFactory.GetDB().useClip();
    /// <summary>
    /// 注册缓存实例（对齐 mooSQL <c>MooClient.useCache</c>）。可换 Redis 等自定义 <see cref="ISooCache"/>。
    /// </summary>
    public SailClient useCache(ISooCache cache)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        return this;
    }

    /// <summary>
    /// 注册运行参数形状（对齐 mooSQL <c>useDataBase(List&lt;DBPosition&gt;)</c>：登记形状，不解析配置源）。
    /// </summary>
    public SailClient useConfig(SailConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (Config == null)
            Config = new SailConfig(this);
        Config.Apply(config);
        return this;
    }

    /// <summary>就地修改已挂载的 <see cref="Config"/>。</summary>
    public SailClient useConfig(Action<SailConfig> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        if (Config == null)
            Config = new SailConfig(this);
        Config.Configure(configure);
        return this;
    }

    /// <summary>登记 / 合并冷热归档与日志分表 Options（不解析配置文件）。</summary>
    public SailClient useDataLifecycle(SailDataLifecycleOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        DataLifecycleOptions ??= new SailDataLifecycleOptions();
        DataLifecycleOptions.Apply(options);
        return this;
    }

    /// <summary>就地修改 <see cref="DataLifecycleOptions"/>。</summary>
    public SailClient useDataLifecycle(Action<SailDataLifecycleOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        DataLifecycleOptions ??= new SailDataLifecycleOptions();
        configure(DataLifecycleOptions);
        return this;
    }

    private FlowCapabilityRegistry _capabilities;
    private FlowCapabilityDispatcher _capabilityDispatcher;

    private RuleEngineRegistry _ruleEngines;
    private ActionMethodRegistry _actionMethods;
    private ScriptMethodRegistry _scriptMethods;
    private ServiceMethodRegistry _serviceMethods;

    private sailflow.storage.SailStorageRegistry _storages;

    /// <summary>
    /// 纯库 IStorage 唯一注册槽（同寿于本 Client；后注册覆盖）。
    /// </summary>
    public sailflow.storage.SailStorageRegistry Storages =>
        _storages ??= new sailflow.storage.SailStorageRegistry();

    /// <summary>Gate / Hook / Notifier 注册表（Client 级）。</summary>
    public FlowCapabilityRegistry Capabilities => _capabilities ??= new FlowCapabilityRegistry(this);

    /// <summary>与 <see cref="Capabilities"/> 同义。</summary>
    public FlowCapabilityRegistry Hooks => Capabilities;

    /// <summary>Gate / Hook / Notifier 分发器。</summary>
    public FlowCapabilityDispatcher CapabilityDispatcher =>
        _capabilityDispatcher ??= new FlowCapabilityDispatcher(this);

    /// <summary>Gate / Hook / Outbox 轻量指标（默认 no-op）。</summary>
    public IFlowCapabilityMetrics CapabilityMetrics { get; set; } = NullFlowCapabilityMetrics.Instance;

    /// <summary>Gate / Hook 行为（Sync 软超时回退、WarnMs 等）。</summary>
    public FlowCapabilityOptions CapabilityOptions { get; set; } = new();

    /// <summary>
    /// 为 true 时：仅 <c>FlowCommandContext.ElevateAdminOps</c>（可信标记）才承认运维位；
    /// 裸设 <c>AdminOps=true</c>（含 HTTP 直绑 Context）在入口被剥离。默认 false（Job/测试兼容）。
    /// 投影宿主建议开启，并统一走 <c>SailFlowCommandRequest.ToManageContext</c>。
    /// </summary>
    public bool RequireTrustedAdminOps { get; set; }

    /// <summary>运行时诊断日志最低级别等（与 <see cref="Log"/> 配套）。</summary>
    public SailLogOptions LogOptions { get; set; } = new();

    private ISailLogger _log;

    /// <summary>
    /// 运行时诊断日志（Gate/Hook/Notifier 进度）。默认 <see cref="ConsoleSailLogger"/>；
    /// 与 <see cref="LogSink"/>（落库）分工。Builder：<c>useLogLevel</c> / <c>useLogger</c>。
    /// </summary>
    public ISailLogger Log
    {
        get => _log ??= new ConsoleSailLogger(() => LogOptions ?? new SailLogOptions());
        set => _log = value ?? NullSailLogger.Instance;
    }

    /// <summary>设置运行时日志最低级别。</summary>
    public SailClient useLogLevel(SailLogLevel level)
    {
        LogOptions ??= new SailLogOptions();
        LogOptions.MinimumLevel = level;
        return this;
    }

    /// <summary>替换运行时日志实现。</summary>
    public SailClient useLogger(ISailLogger logger)
    {
        _log = logger ?? throw new ArgumentNullException(nameof(logger));
        return this;
    }

    /// <summary>Outbox Worker / drain 运行参数（<see cref="SailHookOutboxDrainExtensions.UseHookOutboxDrain(ISailCollection, Action{HookOutboxOptions}, bool)"/> 可覆盖）。</summary>
    public HookOutboxOptions HookOutboxOptions { get; set; } = new();

    private NotifierThrottleHub _notifierThrottleHub;
    private NotifyBatchPool _notifyBatchPool;

    /// <summary>Notifier Outbox 消费侧 <see cref="NotifyThrottleOptions"/> 枢纽（按 handler 名分车道）。</summary>
    public NotifierThrottleHub NotifierThrottleHub =>
        _notifierThrottleHub ??= new NotifierThrottleHub();

    /// <summary>批档通知 Client 池（AddNotifys；提交后入池；无 FlushNow）。</summary>
    public NotifyBatchPool NotifyBatchPool =>
        _notifyBatchPool ??= new NotifyBatchPool(
            warn: (cat, fmt, args) => Log?.Warning(cat, fmt, args),
            debug: (cat, fmt, args) => Log?.Debug(cat, fmt, args));

    /// <summary>
    /// 释放批档通知池并置空；下次访问 <see cref="NotifyBatchPool"/> 可惰性重建。
    /// 宿主停机或测试 TearDown 与 Drain 取消一并调用。
    /// </summary>
    public void disposeNotifyBatchPool()
    {
        var pool = Interlocked.Exchange(ref _notifyBatchPool, null);
        pool?.Dispose();
    }

    /// <summary>
    /// Build 时登记的已装能力快照（UseXxx / ProvideFeature）。宿主探针可读；手动 new 的 Client 为空。
    /// </summary>
    public IReadOnlyList<SailInstalledFeature> InstalledFeatures { get; internal set; } =
        Array.Empty<SailInstalledFeature>();

    /// <summary>是否已登记指定能力名（跨 Phase）。</summary>
    public bool HasFeature(string name) =>
        !string.IsNullOrWhiteSpace(name)
        && InstalledFeatures.Any(f => string.Equals(f.Name, name, StringComparison.Ordinal));

    /// <summary>
    /// 冷热归档 / 冷库 / 引擎日志分表等生命周期参数（默认见 <see cref="SailDataLifecycleOptions"/>）。
    /// Builder：<c>UseDataLifecycle</c>；运行期：<see cref="useDataLifecycle(SailDataLifecycleOptions)"/>。
    /// </summary>
    public SailDataLifecycleOptions DataLifecycleOptions { get; set; } = new();

    private IEngineLogSink _logSink;

    /// <summary>
    /// 引擎诊断日志 Sink。默认写表实现在 sailflow.data（<c>UseSailData</c> / <c>useDefaultTableLogSink</c>）。
    /// </summary>
    public IEngineLogSink LogSink
    {
        get => _logSink;
        set => _logSink = value;
    }

    /// <summary>解析日志 Sink：显式注入优先；未挂载时为空操作（由 sailflow.data 注册 Table Sink）。</summary>
    public IEngineLogSink GetLogSink() =>
        _logSink ??= NullEngineLogSink.Instance;

    /// <summary>替换日志 Sink（如 Host ILogger 适配器 / TableEngineLogSink）。</summary>
    public SailClient useLogSink(IEngineLogSink sink)
    {
        _logSink = sink ?? throw new ArgumentNullException(nameof(sink));
        return this;
    }

    private sailflow.data.HotShard.ISailHotShardRouter _hotShard;

    /// <summary>
    /// 轨迹/变量热表白名单分表路由（默认 <see cref="sailflow.data.HotShard.NullSailHotShardRouter"/>）。
    /// 白名单实现由 sailflow.data <c>UseSailData</c> 按 Options 挂载。
    /// </summary>
    public sailflow.data.HotShard.ISailHotShardRouter HotShard
    {
        get => _hotShard ??= sailflow.data.HotShard.NullSailHotShardRouter.Instance;
        set => _hotShard = value;
    }

    /// <summary>
    /// useHotShard。
    /// </summary>
    public SailClient useHotShard(sailflow.data.HotShard.ISailHotShardRouter router)
    {
        _hotShard = router ?? throw new ArgumentNullException(nameof(router));
        return this;
    }

    /// <summary><see cref="HookOutboxDrainLoop.StartBackground"/> 返回的 CTS（<c>autoStart</c> 或宿主手动启动时赋值）。</summary>
    public CancellationTokenSource HookOutboxDrainCts { get; set; }

    /// <summary>R10：Assignee 自动审批锚点 drain CTS（UseAssign.UseAutoApproveJob AutoStart）。</summary>
    public CancellationTokenSource AssigneeAutoApproveDrainCts { get; set; }

    /// <summary>
    /// 规则引擎注册表（按 <c>sf_rule_set.mode</c> 调度）。实现由业务侧 <see cref="addRuleEngine"/> 挂载。
    /// </summary>
    public RuleEngineRegistry RuleEngines => _ruleEngines ??= new RuleEngineRegistry();

    /// <summary>Action 方法注册表（WebApi/SQL/… 由 runtime <c>UseSailRuntimeDefaults</c>；Python 由 sailflow.action）。</summary>
    public ActionMethodRegistry ActionMethods => _actionMethods ??= new ActionMethodRegistry();

    /// <summary>Script 方法注册表（SQL 由 runtime <c>UseSailRuntimeDefaults</c>；Python 由 sailflow.action）。</summary>
    public ScriptMethodRegistry ScriptMethods => _scriptMethods ??= new ScriptMethodRegistry();

    /// <summary>Service 方法注册表（LocalService/WebApi/… 由 runtime <c>UseSailRuntimeDefaults</c>）。</summary>
    public ServiceMethodRegistry ServiceMethods => _serviceMethods ??= new ServiceMethodRegistry();

    /// <summary>
    /// 消息队列插槽（Message/Signal Throw 发布）。实现由业务侧 <see cref="useMessageQueue"/> / UseBizMsg 挂载。
    /// 未挂载时为 null；EnsurePorts 不会自动创建。
    /// </summary>
    public IMessageQueueService MessageQueue { get; private set; }

    /// <summary>
    /// JSON 序列化方言便捷访问（与 <see cref="SailDialect.Json"/> 同源）。
    /// 实现由业务侧 <see cref="useJsonSerializer"/> / UseBizJson 挂载；未挂载时为 null。
    /// </summary>
    public IJsonSerializer JsonSerializer => Dialect?.Json;

    /// <summary>
    /// 办理人管道插槽（查找待办人 / 流出判定）。实现由 <c>UseAssignees</c> / <c>UseBizAssignees</c> 挂载。
    /// 未挂载时为 null；创建待办须挂管道（R2），不再回落 Specific/Definition/Single。
    /// </summary>
    public IAssigneePipeline AssigneePipeline { get; private set; }

    /// <summary>
    /// 汇聚 Activate/Depart 管道插槽。实现由 <c>UseJoinPolicies</c> / <c>UseBizAssignees</c> 挂载；
    /// Join mediator 经 <see cref="GetJoinPolicyPipelineRequired"/> 取用，未挂则抛异常（不回落硬编码）。
    /// </summary>
    public sailflow.join.IJoinPolicyPipeline JoinPolicyPipeline { get; private set; }

    /// <summary>
    /// 下一跳节点计算管道（Prepare / Evaluator / Filter）。
    /// 由 <c>UseNextStepRoute</c> / <c>UseSailRuntimeDefaults</c> 挂载；未挂或无 Evaluator 时条件求值抛异常。
    /// </summary>
    public INextStepRoutePipeline NextStepRoute { get; private set; }

    /// <summary>
    /// 表达式能力体。由 <c>UseExpressionEngine</c> / <c>UseBizExpressions</c> 挂载；后写覆盖。
    /// 未挂载时为 null；求值经 <see cref="GetExpressionsRequired"/> 快速失败。
    /// </summary>
    public IExpressionEngine Expressions { get; private set; }

    /// <summary>注册消息队列实现（覆盖已有）。</summary>
    public SailClient useMessageQueue(IMessageQueueService messageQueue)
    {
        MessageQueue = messageQueue ?? throw new ArgumentNullException(nameof(messageQueue));
        return this;
    }

    /// <summary>注册 JSON 序列化实现（覆盖已有），挂到方言插槽。</summary>
    public SailClient useJsonSerializer(IJsonSerializer serializer)
    {
        ArgumentNullException.ThrowIfNull(serializer);
        if (Dialect == null)
            throw new InvalidOperationException("SailClient.Dialect is required.");
        Dialect.MountJson(serializer);
        return this;
    }

    /// <summary>注册办理人管道（覆盖已有）。</summary>
    public SailClient useAssigneePipeline(IAssigneePipeline pipeline)
    {
        AssigneePipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline));
        return this;
    }

    /// <summary>注册汇聚判定管道（覆盖已有）。</summary>
    public SailClient useJoinPolicyPipeline(sailflow.join.IJoinPolicyPipeline pipeline)
    {
        JoinPolicyPipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline));
        return this;
    }

    /// <summary>注册下一跳节点计算管道（覆盖已有）。</summary>
    public SailClient useNextStepRoute(INextStepRoutePipeline pipeline)
    {
        NextStepRoute = pipeline ?? throw new ArgumentNullException(nameof(pipeline));
        return this;
    }

    /// <summary>注册表达式能力体（覆盖已有），并灌入已登记的规则引擎。</summary>
    public SailClient useExpressionEngine(IExpressionEngine engine)
    {
        Expressions = engine ?? throw new ArgumentNullException(nameof(engine));
        AttachExpressionsToRuleEngines();
        return this;
    }

    /// <summary>把当前表达式引擎灌进已登记且实现 <see cref="IExpressionEngineAware"/> 的规则引擎。</summary>
    void AttachExpressionsToRuleEngines()
    {
        if (Expressions == null || _ruleEngines == null)
            return;
        foreach (var rule in _ruleEngines.Engines)
        {
            if (rule is IExpressionEngineAware aware)
                aware.UseExpressions(Expressions);
        }
    }

    /// <summary>取得已挂载的表达式引擎；未注册时抛明确异常。</summary>
    public IExpressionEngine GetExpressionsRequired()
        => ExpressionEngineRequire.GetRequired(this);

    /// <summary>取得已挂载的消息队列；未注册时抛明确异常。</summary>
    public IMessageQueueService GetMessageQueueRequired()
    {
        if (MessageQueue != null)
            return MessageQueue;
        throw new InvalidOperationException(
            "No IMessageQueueService registered on SailClient. Call UseBizMsg() / UseRabbitMq() / useMessageQueue(...).");
    }

    /// <summary>取得已挂载的办理人管道；未注册时抛明确异常。</summary>
    public IAssigneePipeline GetAssigneePipelineRequired()
    {
        if (AssigneePipeline != null)
            return AssigneePipeline;
        throw new InvalidOperationException(
            "No IAssigneePipeline registered on SailClient. Call UseBizAssignees() / UseAssignees() / useAssigneePipeline(...).");
    }

    /// <summary>取得已挂载的汇聚判定管道；未注册时抛明确异常（不回落硬编码 token）。</summary>
    public sailflow.join.IJoinPolicyPipeline GetJoinPolicyPipelineRequired()
    {
        if (JoinPolicyPipeline != null)
            return JoinPolicyPipeline;
        throw new InvalidOperationException(
            "No IJoinPolicyPipeline registered on SailClient. Call UseBizAssignees() / UseJoinPolicies() / useJoinPolicyPipeline(...).");
    }

    /// <summary>追加 Gate（同名后注册覆盖）。</summary>
    public SailClient addGate(IFlowGate gate, HookRegistrationOptions options = null)
    {
        Capabilities.RegisterGate(gate, options ?? new HookRegistrationOptions());
        return this;
    }

    /// <summary>追加 Hook（同名后注册覆盖）。</summary>
    public SailClient addHook(IFlowHook hook, HookRegistrationOptions options = null)
    {
        Capabilities.RegisterHook(hook, options ?? new HookRegistrationOptions());
        return this;
    }

    /// <summary>追加流程实例创建 Hook（同名后注册覆盖；固定 Sync）。</summary>
    public SailClient addProcessInstanceCreateHook(
        IProcessInstanceCreateHook hook,
        HookRegistrationOptions options = null)
    {
        Capabilities.RegisterProcessInstanceCreateHook(hook, options ?? new HookRegistrationOptions());
        return this;
    }

    /// <summary>追加待办 Notifier（同名后注册覆盖）。</summary>
    public SailClient addNotifier(ITaskNotifier notifier, HookRegistrationOptions options = null)
    {
        Capabilities.RegisterNotifier(notifier, options ?? new HookRegistrationOptions());
        return this;
    }

    /// <summary>追加动作批待办 Notifier（同名后注册覆盖；提交前写 Outbox）。</summary>
    public SailClient addTasksNotifier(ITasksNotifier notifier, HookRegistrationOptions options = null)
    {
        Capabilities.RegisterTasksNotifier(notifier, options ?? new HookRegistrationOptions());
        return this;
    }

    /// <summary>追加批档待办 Notifier（同名后注册覆盖；提交后入池）。</summary>
    public SailClient addNotifys(ITaskNotifys notifier, NotifyBatchOptions options = null)
    {
        Capabilities.RegisterBatchNotifier(notifier, options ?? new NotifyBatchOptions());
        return this;
    }

    /// <summary>追加规则引擎实现（可多次调用以挂多种 mode）。</summary>
    public SailClient addRuleEngine(IRuleEngine engine)
    {
        RuleEngines.Register(engine);
        if (engine is IExpressionEngineAware aware && Expressions != null)
            aware.UseExpressions(Expressions);
        return this;
    }

    /// <summary>追加 Action 方法处理器（可覆盖同 Method）。</summary>
    public SailClient addActionMethod(IActionMethodHandler handler)
    {
        ActionMethods.Register(handler);
        return this;
    }

    /// <summary>追加 Script 方法处理器（可覆盖同 Method）。</summary>
    public SailClient addScriptMethod(IScriptMethodHandler handler)
    {
        ScriptMethods.Register(handler);
        return this;
    }

    /// <summary>追加 Service 方法处理器（可覆盖同 Method）。</summary>
    public SailClient addServiceMethod(IServiceMethodHandler handler)
    {
        ServiceMethods.Register(handler);
        return this;
    }

    /// <summary>确保起步插槽已挂载。</summary>
    public void EnsurePorts()
    {
        if (DBFactory == null)
            throw new InvalidOperationException("SailClient.DBFactory is required.");
        if (Dialect == null)
            throw new InvalidOperationException("SailClient.Dialect is required.");
        if (Config == null)
            Config = new SailConfig(this);

        Dialect.MountDbFactory(DBFactory);
        if (Dialect.Event == null)
            Dialect.MountEvent(new SailEventHubStub(this));
        if (Dialect.Clock == null)
            Dialect.MountClock(EngineDefaultSailClock.Instance);
        if (_cache == null)
            _cache = CreateDefaultCache();
        if (_ruleEngines == null)
            _ruleEngines = new RuleEngineRegistry();
        if (_actionMethods == null)
            _actionMethods = new ActionMethodRegistry();
        if (_scriptMethods == null)
            _scriptMethods = new ScriptMethodRegistry();
        if (_serviceMethods == null)
            _serviceMethods = new ServiceMethodRegistry();

        // 内置 Action/Script/Service 见 runtime UseSailRuntimeDefaults（BuiltinActionMethods）
        // 双注册 SailId + Guid → Ids.NextEntityRowId（覆盖 moo 内置 Guid 对象路径）
        SailIdExtensions.RegisterMooKeyGenerators(this);
    }

    private ISooCache CreateDefaultCache()
    {
        var days = Config?.ExpiredDays > 0 ? Config.ExpiredDays : 1;
        return new MemorySooCache(TimeSpan.FromDays(days));
    }
}
