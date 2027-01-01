using System;
using sailflow.expr;

namespace sailflow.hosting;

/// <summary>表达式能力体单插槽注册；后一次覆盖前一次。</summary>
public static class SailExpressionEngineExtensions
{
    public const string FeatureName = SailFeatureNames.ExpressionEngine;

    /// <summary>在 Builder 上登记表达式引擎；Build 时挂到 Client。</summary>
    public static SailClientBuilder UseExpressionEngine(this SailClientBuilder builder, IExpressionEngine engine)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(engine);
        builder.Services.UseExpressionEngine(engine);
        return builder;
    }

    /// <summary>在能力集合上登记表达式引擎（覆盖已有）。</summary>
    public static ISailCollection UseExpressionEngine(this ISailCollection services, IExpressionEngine engine)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(engine);
        services.Properties[SailBuilderKeys.ExpressionEngine] = engine;
        services.ProvideFeature(FeatureName, order: 45);
        return services;
    }
}
