namespace sailflow.join;

/// <summary>汇聚管道：按相位解析 Type+Params → 注册表 → Evaluate。</summary>
public class JoinPolicyPipeline : IJoinPolicyPipeline
{
    public JoinCapabilityRegistry Registry { get; }

    public JoinPolicyPipeline(JoinCapabilityRegistry registry)
    {
        Registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    public bool TryEvaluate(JoinInvokeRequest request, out JoinJudgeResult result)
    {
        result = JoinJudgeResult.Waiting("NoRequest", "JoinInvokeRequest is null.");
        if (request == null)
            return false;

        var type = request.PolicyType?.Trim();
        if (string.IsNullOrWhiteSpace(type))
            type = JoinPolicyDefaults.InferType(request.GatewayDirection);

        var config = JoinConfigJson.FromTypeAndParamsJson(type, request.PolicyParamsJson)
                     ?? JoinConfigPair.Create(type);

        var policy = Registry.GetRequired(config.Type);
        var ctx = new JoinPolicyContext { Request = request, Config = config };
        result = policy.Evaluate(ctx);
        return true;
    }
}
