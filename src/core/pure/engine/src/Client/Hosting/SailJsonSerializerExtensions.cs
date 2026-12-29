using System;
using sailflow.hosting;

namespace sailflow.hosting;
/// <summary>
/// JSON 序列化（<see cref="IJsonSerializer"/>）注册。
/// </summary>
public static class SailJsonSerializerExtensions
{
    /// <summary>登记一个 <see cref="IJsonSerializer"/>；Build 时挂到方言 <see cref="SailDialect.Json"/>。</summary>
    public static ISailCollection UseJsonSerializer(this ISailCollection services, IJsonSerializer serializer)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(serializer);
        services.Properties[SailBuilderKeys.JsonSerializer] = serializer;
        services.ProvideFeature(SailFeatureNames.Json, order: 10);
        return services;
    }
}
