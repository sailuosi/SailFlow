using System;
using System.Linq;
using sailflow.biz.ProcessAlert;
using sailflow.events;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.msg.SideEffect;

namespace sailflow.biz.Hosting;

/// <summary>办结通知：登记宿主 <see cref="ProcessCompletionNotifyBase"/> 实现并挂 Completed/Closed Hook。</summary>
public static class ProcessCompletionNotifySailExtensions
{
    public const string FeatureName = "sail.process.completionNotify";
    const string PendingKey = "sail.process.completionNotify.pending";
    const string UsedKey = "sail.process.completionNotify.used";

    /// <summary>登记无参构造实现（Build 时实例化）。</summary>
    public static SailClientBuilder AddProcessCompletionNotify<T>(this SailClientBuilder builder)
        where T : ProcessCompletionNotifyBase
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddProcessCompletionNotify(client =>
        {
            var ctor = typeof(T).GetConstructor(new[] { typeof(SailClient) });
            if (ctor != null)
                return (ProcessCompletionNotifyBase)ctor.Invoke(new object[] { client });

            var empty = typeof(T).GetConstructor(Type.EmptyTypes);
            if (empty != null)
                return (ProcessCompletionNotifyBase)empty.Invoke(null);

            throw new InvalidOperationException(
                $"Type '{typeof(T).FullName}' needs a public ctor (SailClient) or parameterless ctor.");
        });
    }

    /// <summary>登记工厂（可依赖 <see cref="SailClient"/>）。</summary>
    public static SailClientBuilder AddProcessCompletionNotify(
        this SailClientBuilder builder,
        Func<SailClient, ProcessCompletionNotifyBase> factory)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(factory);
        if (builder.Services.Properties.ContainsKey(PendingKey))
        {
            throw new InvalidOperationException(
                "AddProcessCompletionNotify already registered. Only one completion-notify handler is supported.");
        }
        builder.Services.Properties[PendingKey] = factory;
        return builder;
    }

    /// <summary>
    /// PostBuild：挂 BestEffort 办结通知 Hook（Completed / Closed；Mode=Sync 仅入队）。
    /// 须先 <see cref="AddProcessCompletionNotify{T}"/> 或工厂重载。
    /// </summary>
    public static SailClientBuilder UseProcessCompletionNotify(this SailClientBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        if (builder.Services.Properties.TryGetValue(UsedKey, out _))
        {
            throw new InvalidOperationException(
                "UseProcessCompletionNotify already registered. Do not attach a second completion-notify hook.");
        }
        builder.Services.Properties[UsedKey] = true;

        builder.Services.AddFeature(new SailFeatureDescriptor
        {
            Name = FeatureName,
            Phase = SailFeaturePhase.PostBuild,
            Order = 195,
            PostBuild = (client, services) => Register(client, services)
        });
        return builder;
    }

    /// <summary>便捷：登记并启用（无参构造或 <c>(SailClient)</c> 构造）。</summary>
    public static SailClientBuilder UseProcessCompletionNotify<T>(this SailClientBuilder builder)
        where T : ProcessCompletionNotifyBase
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddProcessCompletionNotify<T>().UseProcessCompletionNotify();
    }

    /// <summary>便捷：工厂登记并启用。</summary>
    public static SailClientBuilder UseProcessCompletionNotify(
        this SailClientBuilder builder,
        Func<SailClient, ProcessCompletionNotifyBase> factory)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddProcessCompletionNotify(factory).UseProcessCompletionNotify();
    }

    /// <summary>已 Build 的 Client 上挂载（测试/补挂）。</summary>
    public static SailClient useProcessCompletionNotify(
        this SailClient client,
        ProcessCompletionNotifyBase hook)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(hook);
        Attach(client, hook);
        return client;
    }

    static void Register(SailClient client, ISailCollection services)
    {
        if (!services.Properties.TryGetValue(PendingKey, out var box)
            || box is not Func<SailClient, ProcessCompletionNotifyBase> factory)
        {
            throw new InvalidOperationException(
                "UseProcessCompletionNotify requires AddProcessCompletionNotify(...) first, or call UseProcessCompletionNotify<T>/factory overload.");
        }

        var hook = factory(client)
            ?? throw new InvalidOperationException("ProcessCompletionNotify factory returned null.");
        Attach(client, hook);
    }

    static void Attach(SailClient client, ProcessCompletionNotifyBase hook)
    {
        if (client.Capabilities.Hooks.Any(h =>
                string.Equals(h.Name, ProcessCompletionNotifyBase.HookName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                $"Hook '{ProcessCompletionNotifyBase.HookName}' already registered.");
        }

        client.addHook(
            hook,
            BestEffortHookRegistration.Configure(
                HookMatch.All,
                order: 0,
                EventFireTypeEnum.OnProcessCompleted,
                EventFireTypeEnum.OnProcessClosed));
    }
}
