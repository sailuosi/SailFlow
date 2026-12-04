using sailflow.hosting;
using sailflow.join;
using sailflow.join.Hosting;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

public class JoinPolicyPipelineTests
{
    [Theory]
    [InlineData(null, true, 1.0)]
    [InlineData("", true, 1.0)]
    [InlineData("50%", true, 0.5)]
    [InlineData("100%", true, 1.0)]
    [InlineData("3", false, 3.0)]
    [InlineData("3.5", false, 3.5)]
    public void ThresholdParse_ok(string? raw, bool isRate, double value)
    {
        Assert.True(ThresholdParse.TryParse(raw, out var spec, out var err), err);
        Assert.Equal(isRate, spec.IsRate);
        Assert.Equal(value, spec.Value, 5);
    }

    [Fact]
    public void ThresholdParse_rejects_fullwidth_percent()
    {
        Assert.False(ThresholdParse.TryParse("50％", out _, out var err));
        Assert.Contains("%", err ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public void Threshold_rate_uses_ge_without_ceil()
    {
        Assert.True(ThresholdParse.TryParse("50%", out var spec, out _));
        Assert.False(ThresholdParse.IsSatisfied(spec, 1, 3));
        Assert.True(ThresholdParse.IsSatisfied(spec, 2, 3));
    }

    [Fact]
    public void And_full_waits_until_all()
    {
        var pipe = NewPipeline();
        var r1 = Eval(pipe, JoinPolicyTypeCodes.And, null, JoinPhase.Depart, arrived: 1, denom: 3);
        Assert.True(r1.IsWaiting);

        var r2 = Eval(pipe, JoinPolicyTypeCodes.And, null, JoinPhase.Depart, arrived: 3, denom: 3);
        Assert.True(r2.IsDepart);
    }

    [Fact]
    public void And_threshold_50pct_departs_at_two_of_three()
    {
        var pipe = NewPipeline();
        var waiting = Eval(pipe, JoinPolicyTypeCodes.And, "{\"threshold\":\"50%\"}", JoinPhase.Depart, 1, 3);
        Assert.True(waiting.IsWaiting);

        var depart = Eval(pipe, JoinPolicyTypeCodes.And, "{\"threshold\":\"50%\"}", JoinPhase.Depart, 2, 3);
        Assert.True(depart.IsDepart);
    }

    [Fact]
    public void Dual_slot_activate_earlier_than_depart()
    {
        var client = new SailClient();
        client.UseJoinPolicies();
        var pipe = client.JoinPolicyPipeline!;

        // Activate at 1/3, Depart at full
        var activateReq = new JoinInvokeRequest
        {
            Phase = JoinPhase.Activate,
            PolicyType = JoinPolicyTypeCodes.And,
            PolicyParamsJson = "{\"threshold\":\"1\"}",
            ArrivedCount = 1,
            Denominator = 3,
            GatewayDirection = GatewayDirectionEnum.AndJoin
        };
        Assert.True(pipe.TryEvaluate(activateReq, out var act));
        Assert.True(act.IsActivate);

        var departReq = new JoinInvokeRequest
        {
            Phase = JoinPhase.Depart,
            PolicyType = JoinPolicyTypeCodes.And,
            PolicyParamsJson = null,
            ArrivedCount = 1,
            Denominator = 3,
            GatewayDirection = GatewayDirectionEnum.AndJoin
        };
        Assert.True(pipe.TryEvaluate(departReq, out var dep));
        Assert.True(dep.IsWaiting);

        var decided = JoinTokenDecideLikeMediator(pipe, activateAt: "1", departAt: null, arrived: 1, denom: 3);
        Assert.True(decided.IsActivate);
    }

    [Fact]
    public void XOr_immediate_depart()
    {
        var pipe = NewPipeline();
        var r = Eval(pipe, JoinPolicyTypeCodes.XOr, null, JoinPhase.Depart, 1, 1);
        Assert.True(r.IsDepart);
    }

    [Fact]
    public void UseJoinPolicies_registers_slot()
    {
        var client = new SailClient();
        Assert.Null(client.JoinPolicyPipeline);
        client.UseJoinPolicies();
        Assert.NotNull(client.JoinPolicyPipeline);
        Assert.Same(client.JoinPolicyPipeline, client.GetJoinPolicyPipelineRequired());
    }

    [Fact]
    public void GetJoinPolicyPipelineRequired_throws_when_missing()
    {
        var client = new SailClient();
        var ex = Assert.Throws<InvalidOperationException>(() => client.GetJoinPolicyPipelineRequired());
        Assert.Contains("IJoinPolicyPipeline", ex.Message, StringComparison.Ordinal);
        Assert.Contains("UseJoinPolicies", ex.Message, StringComparison.Ordinal);
    }

    static IJoinPolicyPipeline NewPipeline()
    {
        var reg = new JoinCapabilityRegistry();
        SailJoinExtensions.RegisterBuiltins(reg);
        return new JoinPolicyPipeline(reg);
    }

    static JoinJudgeResult Eval(
        IJoinPolicyPipeline pipe,
        string type,
        string? paramsJson,
        string phase,
        int arrived,
        int denom)
    {
        var req = new JoinInvokeRequest
        {
            Phase = phase,
            PolicyType = type,
            PolicyParamsJson = paramsJson,
            ArrivedCount = arrived,
            Denominator = denom,
            GatewayDirection = GatewayDirectionEnum.AndJoin
        };
        Assert.True(pipe.TryEvaluate(req, out var result));
        return result;
    }

    /// <summary>镜像 JoinTokenGatewayHelper：Activate 过、Depart 未过 → Activate。</summary>
    static JoinJudgeResult JoinTokenDecideLikeMediator(
        IJoinPolicyPipeline pipe,
        string? activateAt,
        string? departAt,
        int arrived,
        int denom)
    {
        var actParams = activateAt == null ? null : "{\"threshold\":\"" + activateAt + "\"}";
        var depParams = departAt == null ? null : "{\"threshold\":\"" + departAt + "\"}";

        Assert.True(pipe.TryEvaluate(new JoinInvokeRequest
        {
            Phase = JoinPhase.Activate,
            PolicyType = JoinPolicyTypeCodes.And,
            PolicyParamsJson = actParams,
            ArrivedCount = arrived,
            Denominator = denom,
            GatewayDirection = GatewayDirectionEnum.AndJoin
        }, out var act));

        if (act.IsWaiting)
            return act;

        Assert.True(pipe.TryEvaluate(new JoinInvokeRequest
        {
            Phase = JoinPhase.Depart,
            PolicyType = JoinPolicyTypeCodes.And,
            PolicyParamsJson = depParams,
            ArrivedCount = arrived,
            Denominator = denom,
            GatewayDirection = GatewayDirectionEnum.AndJoin
        }, out var dep));

        if (dep.IsDepart)
            return dep;
        return JoinJudgeResult.Activate("ActivateOnly", "waiting depart");
    }
}
