using System;
using sailflow.hosting;
using sailflow.runtime;

namespace sailflow.hosting;

/// <summary>runtime 时钟实现注册。</summary>
public static class SailClockRuntimeExtensions
{
    /// <summary>登记本地时钟 <see cref="LocalSailClock"/>。</summary>
    public static SailClientBuilder UseLocalClock(this SailClientBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.UseClock(LocalSailClock.Instance);
    }

    /// <summary>登记本地时钟。</summary>
    public static ISailCollection UseLocalClock(this ISailCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.UseClock(LocalSailClock.Instance);
    }

    /// <summary>未登记时钟时挂 runtime 默认 UTC 实现。</summary>
    public static ISailCollection UseUtcClockDefault(this ISailCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!services.Properties.ContainsKey(SailBuilderKeys.Clock))
            services.UseClock(UtcSailClock.Instance);
        return services;
    }
}
