using System;
using sailflow.expr;
using sailflow.hosting;
using sailflow.hub.Expr;

namespace sailflow.hub.Hosting;

/// <summary>挂载默认 LINQ 表达式能力体；后写 <c>UseExpressionEngine</c> 可覆盖。</summary>
public static class BizExpressionsSailExtensions
{
    /// <summary>在 Builder 上挂默认 <see cref="LinqExpressionEngine"/>。</summary>
    public static SailClientBuilder UseBizExpressions(this SailClientBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.UseBizExpressions();
        return builder;
    }

    /// <summary>在能力集合上挂默认表达式引擎，并在 Build 后灌进规则引擎。</summary>
    public static ISailCollection UseBizExpressions(this ISailCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.UseExpressionEngine(new LinqExpressionEngine());
        services.AddFeature(new SailFeatureDescriptor
        {
            Name = SailFeatureNames.ExpressionEngine + ".bind-rules",
            Phase = SailFeaturePhase.PostBuild,
            Order = 46,
            PostBuild = (client, _) => BindRuleEngines(client),
        });
        return services;
    }

    /// <summary>已 Build 的 Client：若尚未挂表达式引擎则挂默认实现，并灌进规则引擎。</summary>
    public static SailClient UseBizExpressions(this SailClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        if (client.Expressions == null)
            client.useExpressionEngine(new LinqExpressionEngine());
        else
            BindRuleEngines(client);
        return client;
    }

    static void BindRuleEngines(SailClient client)
    {
        var expr = client.Expressions;
        if (expr == null)
            return;
        foreach (var engine in client.RuleEngines.Engines)
        {
            if (engine is IExpressionEngineAware aware)
                aware.UseExpressions(expr);
        }
    }
}
