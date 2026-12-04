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

    [Fact]
    public void And_cancelRemaining_false_by_default()
    {
        var pipe = NewPipeline();
        var r = Eval(pipe, JoinPolicyTypeCodes.And, null, JoinPhase.Depart, 2, 2);
        Assert.True(r.IsDepart);
        Assert.False(r.CancelRemainingBranches);
    }

    [Fact]
    public void And_cancelRemaining_true_when_configured()
    {
        var pipe = NewPipeline();
        var r = Eval(pipe, JoinPolicyTypeCodes.And, "{\"cancelRemaining\":true}", JoinPhase.Depart, 2, 2);
        Assert.True(r.IsDepart);
        Assert.True(r.CancelRemainingBranches);
    }

    [Fact]
    public void EOr_defaults_cancelRemaining_true()
    {
        var pipe = NewPipeline();
        var r = Eval(pipe, JoinPolicyTypeCodes.EOr, null, JoinPhase.Depart, 1, 1);
        Assert.True(r.IsDepart);
        Assert.True(r.CancelRemainingBranches);
    }

    [Fact]
    public void EOr_can_disable_cancelRemaining()
    {
        var pipe = NewPipeline();
        var r = Eval(pipe, JoinPolicyTypeCodes.EOr, "{\"cancelRemaining\":false}", JoinPhase.Depart, 1, 1);
        Assert.True(r.IsDepart);
        Assert.False(r.CancelRemainingBranches);
    }

    [Fact]
    public void InferType_EOrJoin_is_EOr()
    {
        Assert.Equal(JoinPolicyTypeCodes.EOr, JoinPolicyDefaults.InferType(GatewayDirectionEnum.EOrJoin));
    }

    [Fact]
    public void Branches_All_waits_until_all_designated()
    {
        var pipe = NewPipeline();
        var json = "{\"branches\":\"t1,t2\",\"branchMode\":\"All\"}";
        var wait = EvalBranches(pipe, JoinPolicyTypeCodes.And, json, JoinPhase.Depart, new[] { "t1" });
        Assert.True(wait.IsWaiting);
        Assert.Equal("BranchesPending", wait.ReasonCode);

        var ok = EvalBranches(pipe, JoinPolicyTypeCodes.And, json, JoinPhase.Depart, new[] { "t1", "t2" });
        Assert.True(ok.IsDepart);
        Assert.Equal("BranchesMet", ok.ReasonCode);
    }

    [Fact]
    public void Branches_Any_departs_on_first_designated()
    {
        var pipe = NewPipeline();
        var json = "{\"branches\":[\"t1\",\"t2\"],\"branchMode\":\"Any\"}";
        var wait = EvalBranches(pipe, JoinPolicyTypeCodes.And, json, JoinPhase.Depart, new[] { "t9" });
        Assert.True(wait.IsWaiting);

        var ok = EvalBranches(pipe, JoinPolicyTypeCodes.And, json, JoinPhase.Depart, new[] { "t9", "t2" });
        Assert.True(ok.IsDepart);
    }

    [Fact]
    public void Branches_takes_precedence_over_threshold()
    {
        var pipe = NewPipeline();
        // threshold 1 would pass on arrivedCount=1, but branches All needs t1+t2
        var json = "{\"threshold\":\"1\",\"branches\":\"t1,t2\",\"branchMode\":\"All\"}";
        var req = new JoinInvokeRequest
        {
            Phase = JoinPhase.Depart,
            PolicyType = JoinPolicyTypeCodes.And,
            PolicyParamsJson = json,
            ArrivedCount = 1,
            Denominator = 3,
            CurrentTransitionId = "t1",
            ArrivedTransitionIds = new[] { "t1" },
            GatewayDirection = GatewayDirectionEnum.AndJoin
        };
        Assert.True(pipe.TryEvaluate(req, out var r));
        Assert.True(r.IsWaiting);
        Assert.Equal("BranchesPending", r.ReasonCode);
    }

    [Fact]
    public void Branches_Any_uses_CurrentTransitionId_when_list_empty()
    {
        var pipe = NewPipeline();
        var json = "{\"branches\":\"tA\",\"branchMode\":\"Any\"}";
        var req = new JoinInvokeRequest
        {
            Phase = JoinPhase.Depart,
            PolicyType = JoinPolicyTypeCodes.And,
            PolicyParamsJson = json,
            ArrivedCount = 1,
            Denominator = 2,
            CurrentTransitionId = "tA",
            ArrivedTransitionIds = null,
            GatewayDirection = GatewayDirectionEnum.AndJoin
        };
        Assert.True(pipe.TryEvaluate(req, out var r));
        Assert.True(r.IsDepart);
    }

    [Fact]
    public void XOr_with_branches_Any_filters_non_designated()
    {
        var pipe = NewPipeline();
        var json = "{\"branches\":\"only\",\"branchMode\":\"Any\"}";
        var miss = EvalBranches(pipe, JoinPolicyTypeCodes.XOr, json, JoinPhase.Depart, new[] { "other" });
        Assert.True(miss.IsWaiting);

        var hit = EvalBranches(pipe, JoinPolicyTypeCodes.XOr, json, JoinPhase.Depart, new[] { "only" });
        Assert.True(hit.IsDepart);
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

    static JoinJudgeResult EvalBranches(
        IJoinPolicyPipeline pipe,
        string type,
        string? paramsJson,
        string phase,
        string[] arrivedIds)
    {
        var req = new JoinInvokeRequest
        {
            Phase = phase,
            PolicyType = type,
            PolicyParamsJson = paramsJson,
            ArrivedCount = arrivedIds.Length,
            Denominator = Math.Max(arrivedIds.Length, 1),
            CurrentTransitionId = arrivedIds.Length > 0 ? arrivedIds[^1] : null,
            ArrivedTransitionIds = arrivedIds,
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
