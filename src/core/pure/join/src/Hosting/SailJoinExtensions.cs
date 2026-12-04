using sailflow.hosting;
using sailflow.join.Builtin;
using sailflow.utils;

namespace sailflow.join.Hosting;

/// <summary>挂载汇聚判定管道与内置 Type。</summary>
public static class SailJoinExtensions
{
    public const string FeatureName = SailFeatureNames.JoinPolicies;

    /// <summary>创建默认 Registry、注册内置、注入 <see cref="IJoinPolicyPipeline"/>。</summary>
    public static SailClient UseJoinPolicies(this SailClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        var registry = new JoinCapabilityRegistry();
        RegisterBuiltins(registry);
        var pipeline = new JoinPolicyPipeline(registry);
        client.useJoinPolicyPipeline(pipeline);
        return client;
    }

    /// <summary>ISailCollection 能力包。</summary>
    public static ISailCollection UseJoinPolicies(this ISailCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddFeature(new SailFeatureDescriptor
        {
            Name = FeatureName,
            Order = 42,
            Phase = SailFeaturePhase.ConfigureClient,
            ConfigureClient = (client, _) => client.UseJoinPolicies()
        });
        return services;
    }

    /// <summary>Builder 能力包：Build 时挂 UseJoinPolicies。</summary>
    public static SailClientBuilder UseJoinPolicies(this SailClientBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.UseJoinPolicies();
        return builder;
    }

    public static void RegisterBuiltins(JoinCapabilityRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.Register(new AndJoinPolicy());
        registry.Register(new OrJoinPolicy());
        registry.Register(new XOrJoinPolicy());
        registry.Register(new EOrJoinPolicy());
    }

    public static SailClient useJoinPolicy(this SailClient client, IJoinPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(policy);
        EnsurePipeline(client).Registry.Register(policy);
        return client;
    }

    public static SailClient useJoinPolicy(
        this SailClient client,
        string type,
        Func<JoinPolicyContext, JoinJudgeResult> evaluate)
    {
        ArgumentNullException.ThrowIfNull(evaluate);
        return client.useJoinPolicy(new DelegateJoinPolicy(type, evaluate));
    }

    static JoinPolicyPipeline EnsurePipeline(SailClient client)
    {
        if (client.JoinPolicyPipeline is JoinPolicyPipeline existing)
            return existing;

        var registry = new JoinCapabilityRegistry();
        RegisterBuiltins(registry);
        var pipeline = new JoinPolicyPipeline(registry);
        client.useJoinPolicyPipeline(pipeline);
        return pipeline;
    }

    private sealed class DelegateJoinPolicy : IJoinPolicy
    {
        private readonly Func<JoinPolicyContext, JoinJudgeResult> _evaluate;

        public DelegateJoinPolicy(string type, Func<JoinPolicyContext, JoinJudgeResult> evaluate)
        {
            Type = type ?? throw new ArgumentNullException(nameof(type));
            _evaluate = evaluate;
        }

        public string Type { get; }

        public JoinJudgeResult Evaluate(JoinPolicyContext ctx) => _evaluate(ctx);
    }
}
