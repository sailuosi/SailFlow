using System;
using sailflow.AI.Runtime;
using sailflow.hosting;

namespace sailflow.AI.Hosting;

/// <summary>业务侧 AI 组合：按选项登记默认执行器，可选登记已废弃的建表占位。</summary>
public static class BizAiSailExtensions
{
    /// <summary>挂载业务 AI。默认登记 <see cref="AiRuntime.UseDefaultExecutor"/>。</summary>
    public static ISailCollection UseBizAI(
        this ISailCollection services,
        Action<BizAiOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var opt = new BizAiOptions();
        configure?.Invoke(opt);

        if (opt.RegisterExecutor)
        {
            services.AddFeature(new SailFeatureDescriptor
            {
                Name = "BizAI",
                Phase = SailFeaturePhase.ConfigureClient,
                Order = 200,
                ConfigureClient = (client, _) => AiRuntime.UseDefaultExecutor(client)
            });
        }

        if (opt.EnsureTables)
        {
            services.AddFeature(new SailFeatureDescriptor
            {
                Name = "BizAI.Schema",
                Phase = SailFeaturePhase.PostBuild,
                Order = 920,
                DependsOn = new[] { SailFeatureNames.Database },
                PostBuild = (client, _) => AiRuntime.EnsureTables(client.UseRunSQL())
            });
        }

        return services;
    }
}
