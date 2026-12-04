using sailflow.assignee.Adapt;
using sailflow.assignee.Builtin;
using sailflow.assignee;
using sailflow.hosting;
using sailflow.utils;

namespace sailflow.assignee.Hosting;

/// <summary>挂载办理人管道与内置 Type（后注册可覆盖）。</summary>
public static class SailAssigneeExtensions
{
    public const string FeatureName = SailFeatureNames.Assignee;

    /// <summary>创建默认 Registry、注册内置、注入 <see cref="IAssigneePipeline"/>。</summary>
    public static SailClient UseAssignees(this SailClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        var registry = new AssigneeCapabilityRegistry();
        RegisterBuiltins(registry);
        var pipeline = new AssigneePipeline(registry) { Sail = client };
        WireBpmnConfigReaders(pipeline, client);
        client.useAssigneePipeline(pipeline);
        return client;
    }

    /// <summary>挂上 BPMN ConfigPair 读取（显式 sf:assigneeResolve / sf:leaveJudge 优先）。</summary>
    public static void WireBpmnConfigReaders(AssigneePipeline pipeline, SailClient client)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(client);
        pipeline.ResolveConfigReader = req => BpmnAssigneeConfigReader.ReadResolve(client, req);
        pipeline.LeaveConfigReader = req => BpmnAssigneeConfigReader.ReadLeave(client, req);
    }

    public static SailClient useAssigneeResolver(this SailClient client, IAssigneeResolver resolver)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(resolver);
        var pipeline = EnsurePipeline(client);
        pipeline.Registry.Register(resolver);
        return client;
    }

    /// <summary>注册 Resolver 并限定适用办理角色（空/省略 = 全角色）。</summary>
    public static SailClient useAssigneeResolver(
        this SailClient client,
        IAssigneeResolver resolver,
        params int[] applicableRoles)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(resolver);
        var pipeline = EnsurePipeline(client);
        pipeline.Registry.Register(resolver, applicableRoles);
        return client;
    }

    /// <summary>R10：优先泛型注册 Resolver。</summary>
    public static SailClient useAssigneeResolver<TResolver>(this SailClient client)
        where TResolver : class, IAssigneeResolver, new() =>
        client.useAssigneeResolver(new TResolver());

    public static SailClient useAssigneeResolver(
        this SailClient client,
        string type,
        Func<AssigneeResolveContext, PerformerList> resolve)
    {
        ArgumentNullException.ThrowIfNull(resolve);
        return client.useAssigneeResolver(new DelegateAssigneeResolver(type, resolve));
    }

    public static SailClient useAssigneeResolver(
        this SailClient client,
        string type,
        Func<AssigneeResolveContext, PerformerList> resolve,
        params int[] applicableRoles)
    {
        ArgumentNullException.ThrowIfNull(resolve);
        return client.useAssigneeResolver(new DelegateAssigneeResolver(type, resolve), applicableRoles);
    }

    public static SailClient useAssigneeFilter(this SailClient client, IAssigneeResolveFilter filter, int? order = null)
    {
        ArgumentNullException.ThrowIfNull(filter);
        EnsurePipeline(client).AddFilter(filter, order);
        return client;
    }

    public static SailClient useAssigneeFilter<TFilter>(this SailClient client, int? order = null)
        where TFilter : class, IAssigneeResolveFilter, new() =>
        client.useAssigneeFilter(new TFilter(), order);

    public static SailClient useAssigneeEmptyAction(this SailClient client, IAssigneeEmptyAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        EnsurePipeline(client).RegisterEmptyAction(action);
        return client;
    }

    public static SailClient useAssigneeEmptyAction<TAction>(this SailClient client)
        where TAction : class, IAssigneeEmptyAction, new() =>
        client.useAssigneeEmptyAction(new TAction());

    public static SailClient useLeaveJudge(this SailClient client, IActivityLeaveJudge judge)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(judge);
        var pipeline = EnsurePipeline(client);
        pipeline.Registry.Register(judge);
        return client;
    }

    public static SailClient useLeaveJudge(
        this SailClient client,
        string type,
        Func<LeaveJudgeContext, LeaveJudgeResult> canLeave)
    {
        ArgumentNullException.ThrowIfNull(canLeave);
        return client.useLeaveJudge(new DelegateLeaveJudge(type, canLeave));
    }

    /// <summary>等同 <see cref="SailAssignExtensions.UseAssign"/> 无额外配置（内置 Resolve/Leave + RejectEmpty）。</summary>
    public static ISailCollection UseAssignees(this ISailCollection services) =>
        services.UseAssign();

    /// <summary>等同 <see cref="SailAssignExtensions.UseAssign"/> 无额外配置。</summary>
    public static SailClientBuilder UseAssignees(this SailClientBuilder builder) =>
        builder.UseAssign();

    public static void RegisterBuiltins(AssigneeCapabilityRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.Register(new SpecificAssigneeResolver());
        registry.Register(new FixedUsersAssigneeResolver());
        registry.Register(new RoleGroupAssigneeResolver());
        registry.Register(new ProcessRelativeAssigneeResolver());
        registry.Register(new AnyManAssigneeResolver());
        // S4 扩展型（可继承 / 业务同码覆盖）
        registry.Register(new UnitMapAssigneeResolver());
        registry.Register(new JobRelativeAssigneeResolver());
        registry.Register(new BusinessCallbackAssigneeResolver());
        registry.Register(new ExpressionAssigneeResolver());
        registry.Register(new FallbackAssigneeResolver());
        registry.Register(new RaceLeaveJudge());
        registry.Register(new CollaborateLeaveJudge());
        registry.Register(new GroupRaceLeaveJudge());
        registry.Register(new GroupCollaborateLeaveJudge());
        registry.Register(new CaptainLeaveJudge());
    }

    /// <summary>
    /// 启用实例预选算人：注册 Type=<see cref="AssigneeResolveTypeCodes.Preselect"/> 的
    /// <see cref="PreselectAssigneeResolver"/>（绑定 <paramref name="store"/>）。
    /// 默认不进内置 RegisterBuiltins；产品宿主显式调用。
    /// </summary>
    public static SailClient UsePreselectAssignees(
        this SailClient client,
        IPreselectAssigneeStore store)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(store);
        return client.useAssigneeResolver(new PreselectAssigneeResolver(store));
    }

    /// <summary>
    /// 挂接 Pick 自选落库仓（<see cref="IPickedAssigneeStore"/>）。
    /// 未调用时管道用 <see cref="NoopPickedAssigneeStore"/>（不落库）；须节点 Params <c>persistPick=true</c> 才 Load/Store。
    /// </summary>
    public static SailClient UsePickedAssignees(this SailClient client, IPickedAssigneeStore store)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(store);
        EnsurePipeline(client).PickedStore = store;
        return client;
    }

    /// <summary>注册业务回调（BusinessCallback.Params.callback）。</summary>
    public static SailClient useAssigneeBusinessCallback(
        this SailClient client,
        IAssigneeBusinessCallback callback)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(callback);
        EnsurePipeline(client).Callbacks.Register(callback);
        return client;
    }

    public static SailClient useAssigneeBusinessCallback(
        this SailClient client,
        string name,
        Func<AssigneeResolveContext, PerformerList> resolve)
    {
        ArgumentNullException.ThrowIfNull(resolve);
        EnsurePipeline(client).Callbacks.Register(name, resolve);
        return client;
    }

    private static AssigneePipeline EnsurePipeline(SailClient client)
    {
        if (client.AssigneePipeline is AssigneePipeline pipeline)
        {
            pipeline.Sail ??= client;
            return pipeline;
        }

        var registry = new AssigneeCapabilityRegistry();
        RegisterBuiltins(registry);
        pipeline = new AssigneePipeline(registry) { Sail = client };
        WireBpmnConfigReaders(pipeline, client);
        client.useAssigneePipeline(pipeline);
        return pipeline;
    }

    private sealed class DelegateAssigneeResolver : IAssigneeResolver
    {
        private readonly Func<AssigneeResolveContext, PerformerList> _resolve;

        public DelegateAssigneeResolver(string type, Func<AssigneeResolveContext, PerformerList> resolve)
        {
            Type = type ?? throw new ArgumentNullException(nameof(type));
            _resolve = resolve;
        }

        public string Type { get; }

        public PerformerList Resolve(AssigneeResolveContext ctx) => _resolve(ctx);
    }

    private sealed class DelegateLeaveJudge : IActivityLeaveJudge
    {
        private readonly Func<LeaveJudgeContext, LeaveJudgeResult> _canLeave;

        public DelegateLeaveJudge(string type, Func<LeaveJudgeContext, LeaveJudgeResult> canLeave)
        {
            Type = type ?? throw new ArgumentNullException(nameof(type));
            _canLeave = canLeave;
        }

        public string Type { get; }

        public LeaveJudgeResult CanLeave(LeaveJudgeContext ctx) => _canLeave(ctx);
    }
}
