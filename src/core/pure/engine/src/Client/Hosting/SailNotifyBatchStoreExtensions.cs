using System;
using sailflow.hooks;

namespace sailflow.hosting;

/// <summary>可选挂载批档通知硬化 Store（C29）。</summary>
public static class SailNotifyBatchStoreExtensions
{
    /// <summary>Builder 期登记：Build 后写入 <see cref="SailClient.NotifyBatchPool"/>。</summary>
    public static ISailCollection UseNotifyBatchStore(
        this ISailCollection services,
        INotifyBatchStore store)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(store);
        services.Properties[SailBuilderKeys.NotifyBatchStore] = store;
        services.ProvideFeature(SailFeatureNames.NotifyBatchStore, order: 34);
        return services;
    }

    /// <summary>Builder 轨。</summary>
    public static SailClientBuilder UseNotifyBatchStore(
        this SailClientBuilder builder,
        INotifyBatchStore store)
    {
        builder.Services.UseNotifyBatchStore(store);
        return builder;
    }

    /// <summary>运行期挂载。</summary>
    public static SailClient useNotifyBatchStore(this SailClient client, INotifyBatchStore store)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(store);
        client.NotifyBatchPool.UseStore(store);
        return client;
    }

    /// <summary>Build 后应用 pending Store（由 <see cref="SailClientBuilder.Build"/> 调用）。</summary>
    internal static void ApplyPendingStore(SailClient client, ISailCollection services)
    {
        if (services.Properties.TryGetValue(SailBuilderKeys.NotifyBatchStore, out var box)
            && box is INotifyBatchStore store)
        {
            client.NotifyBatchPool.UseStore(store);
        }
    }
}
