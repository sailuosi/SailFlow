using System;
using System.Collections.Generic;
using System.Linq;
using sailflow.biz.Approval;
using sailflow.hosting;
using sailflow.hooks;

namespace sailflow.biz.Hosting;

/// <summary>审批业务门面：DI 登记 + Sync 终态 Hook + Completing Gate。</summary>
public static class ApprovalBusinessSailExtensions
{
    public const string FeatureName = "sail.approval.lifecycle";
    const string PendingKey = "sail.approval.pendingHandlers";
    const string UsedKey = "sail.approval.lifecycle.used";
    const string OptionsKey = "sail.approval.lifecycle.options";

    /// <summary>登记无参构造 Handler（Build 时实例化；同 BizChannel 重复失败）。</summary>
    public static SailClientBuilder AddApprovalBusiness<T>(this SailClientBuilder builder)
        where T : class, ISailApprovalBusiness, new()
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddApprovalBusiness(_ => new T());
    }

    /// <summary>登记工厂（可依赖 <see cref="SailClient"/>）。</summary>
    public static SailClientBuilder AddApprovalBusiness(
        this SailClientBuilder builder,
        Func<SailClient, ISailApprovalBusiness> factory)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(factory);
        GetPending(builder.Services).Add(factory);
        return builder;
    }

    /// <summary>
    /// PostBuild：挂 Sync Lifecycle Hook（Finish/Aborted）与 Completing Gate（默认 Match=All）。
    /// 重复调用失败；勿再并行挂旧三事件全进 OnFinish 的 Hook。
    /// </summary>
    public static SailClientBuilder UseApprovalBusiness(this SailClientBuilder builder)
        => builder.UseApprovalBusiness(configure: null);

    /// <summary>
    /// PostBuild：挂 Sync Lifecycle Hook 与 Completing Gate；可通过 <paramref name="configure"/> 收窄 Match 等。
    /// 未配置项保持历史默认（Match=All、默认终态 Events、挂 Gate）。
    /// </summary>
    public static SailClientBuilder UseApprovalBusiness(
        this SailClientBuilder builder,
        Action<ApprovalBusinessOptions>? configure)
    {
        ArgumentNullException.ThrowIfNull(builder);

        if (builder.Services.Properties.TryGetValue(UsedKey, out _))
        {
            throw new InvalidOperationException(
                "UseApprovalBusiness already registered. Do not attach a second approval lifecycle hook.");
        }
        builder.Services.Properties[UsedKey] = true;

        var options = new ApprovalBusinessOptions();
        configure?.Invoke(options);
        builder.Services.Properties[OptionsKey] = options;

        builder.Services.AddFeature(new SailFeatureDescriptor
        {
            Name = FeatureName,
            Phase = SailFeaturePhase.PostBuild,
            Order = 190,
            PostBuild = (client, services) => Register(client, services)
        });
        return builder;
    }

    /// <summary>已 Build 的 Client 上挂载（测试/补挂）；默认 Match=All。</summary>
    public static SailClient useApprovalBusiness(
        this SailClient client,
        IEnumerable<ISailApprovalBusiness> handlers,
        bool registerCompletingGate = true)
    {
        ArgumentNullException.ThrowIfNull(client);
        return client.useApprovalBusiness(handlers, o => o.RegisterCompletingGate = registerCompletingGate);
    }

    /// <summary>已 Build 的 Client 上挂载；可配置 Match / Events / Gate。</summary>
    public static SailClient useApprovalBusiness(
        this SailClient client,
        IEnumerable<ISailApprovalBusiness> handlers,
        Action<ApprovalBusinessOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(configure);
        var options = new ApprovalBusinessOptions();
        configure(options);
        var registry = new SailApprovalBusinessRegistry(handlers);
        Attach(client, registry, options);
        return client;
    }

    static void Register(SailClient client, ISailCollection services)
    {
        var factories = GetPending(services);
        var list = new List<ISailApprovalBusiness>(factories.Count);
        foreach (var f in factories)
            list.Add(f(client));

        var registry = new SailApprovalBusinessRegistry(list);
        var options = services.Properties.TryGetValue(OptionsKey, out var box)
                      && box is ApprovalBusinessOptions o
            ? o
            : new ApprovalBusinessOptions();
        Attach(client, registry, options);
    }

    static void Attach(
        SailClient client,
        SailApprovalBusinessRegistry registry,
        ApprovalBusinessOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ValidateMatch(options);

        if (client.Capabilities.Hooks.Any(h =>
                string.Equals(h.Name, SailApprovalBusinessLifecycleHook.HookName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                $"Hook '{SailApprovalBusinessLifecycleHook.HookName}' already registered.");
        }

        var events = options.ResolveEvents();
        client.addHook(new SailApprovalBusinessLifecycleHook(registry), o =>
        {
            o.Match = options.Match;
            o.ProcessCodes = options.ProcessCodes;
            o.ProcessIds = options.ProcessIds;
            o.ActivityCodes = options.ActivityCodes;
            o.Mode = HookMode.Sync;
            o.Events = events;
        });

        AttachNextStepPrepares(client, registry);

        if (!options.RegisterCompletingGate)
            return;

        if (client.Capabilities.Gates.Any(g =>
                string.Equals(g.Name, SailApprovalCompletingGate.GateName, StringComparison.OrdinalIgnoreCase)))
            return;

        client.addGate(
            new SailApprovalCompletingGate(registry, options.CompletingOperations),
            o =>
            {
                o.Match = options.Match;
                o.ProcessCodes = options.ProcessCodes;
                o.ProcessIds = options.ProcessIds;
                o.ActivityCodes = options.ActivityCodes;
            });
    }

    static void AttachNextStepPrepares(SailClient client, SailApprovalBusinessRegistry registry)
    {
        client.UseNextStepRoute(route =>
        {
            foreach (var handler in registry.Handlers)
            {
                var channel = SailApprovalBusinessScope.ResolveBizChannel(handler);
                route.SetScopeDefaults(
                    bizChannels: string.IsNullOrWhiteSpace(channel) ? null : [channel],
                    groupCodes: handler.GroupCodes,
                    appTypes: handler.AppTypes,
                    processIds: handler.ProcessIds);
                handler.OnNextStepPrepare(route);
                route.ClearScopeDefaults();
            }
        });
    }

    static void ValidateMatch(ApprovalBusinessOptions options)
    {
        if (options.Match != HookMatch.Whitelist)
            return;

        var hasCodes = options.ProcessCodes is { Length: > 0 };
        var hasIds = options.ProcessIds is { Length: > 0 };
        if (hasCodes || hasIds)
            return;

        throw new InvalidOperationException(
            "ApprovalBusinessOptions: Match=Whitelist requires non-empty ProcessCodes and/or ProcessIds; " +
            "otherwise the lifecycle hook never matches.");
    }

    static List<Func<SailClient, ISailApprovalBusiness>> GetPending(ISailCollection services)
    {
        if (services.Properties.TryGetValue(PendingKey, out var box)
            && box is List<Func<SailClient, ISailApprovalBusiness>> list)
            return list;

        list = new List<Func<SailClient, ISailApprovalBusiness>>();
        services.Properties[PendingKey] = list;
        return list;
    }
}
