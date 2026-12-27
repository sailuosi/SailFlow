using System;

namespace sailflow.hosting;

/// <summary>时钟插槽注册。</summary>
public static class SailClockExtensions
{
    /// <summary>在 Builder 上登记时钟；Build 时挂到方言。</summary>
    public static SailClientBuilder UseClock(this SailClientBuilder builder, ISailClock clock)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(clock);
        builder.Services.UseClock(clock);
        return builder;
    }

    /// <summary>在能力集合上登记时钟。</summary>
    public static ISailCollection UseClock(this ISailCollection services, ISailClock clock)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(clock);
        services.Properties[SailBuilderKeys.Clock] = clock;
        return services;
    }

    /// <summary>立即挂到已组装的 Client 方言。</summary>
    public static SailClient useClock(this SailClient client, ISailClock clock)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(clock);
        if (client.Dialect == null)
            throw new InvalidOperationException("SailClient.Dialect is required.");
        client.Dialect.MountClock(clock);
        return client;
    }
}
