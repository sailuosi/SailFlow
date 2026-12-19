using sailflow.run;
using Xunit;

namespace sailflow.engine.tests;

public class JoinLateArrivalGateTests
{
    [Theory]
    [InlineData(null, JoinLateArrivalGate.PolicyReenter)]
    [InlineData("", JoinLateArrivalGate.PolicyReenter)]
    [InlineData("{}", JoinLateArrivalGate.PolicyReenter)]
    [InlineData("{\"threshold\":\"50%\"}", JoinLateArrivalGate.PolicyReenter)]
    [InlineData("{\"lateArrival\":\"Reenter\"}", JoinLateArrivalGate.PolicyReenter)]
    [InlineData("{\"lateArrival\":\"reenter\"}", JoinLateArrivalGate.PolicyReenter)]
    [InlineData("{\"lateArrival\":\"Ignore\"}", JoinLateArrivalGate.PolicyIgnore)]
    [InlineData("{\"lateArrival\":\"ignore\"}", JoinLateArrivalGate.PolicyIgnore)]
    [InlineData("{\"lateArrival\":\"Reject\"}", JoinLateArrivalGate.PolicyReject)]
    [InlineData("{\"lateArrival\":\"REJECT\"}", JoinLateArrivalGate.PolicyReject)]
    public void ParsePolicy_ok(string? json, string expected)
    {
        Assert.Equal(expected, JoinLateArrivalGate.ParsePolicy(json));
    }

    [Theory]
    [InlineData("{not-json")]
    [InlineData("{\"lateArrival\":")]
    public void ParsePolicy_rejects_malformed_json(string json)
    {
        var ex = Assert.Throws<WfRuntimeException>(() => JoinLateArrivalGate.ParsePolicy(json));
        Assert.Contains(JoinLateArrivalGate.ReasonBadLateArrival, ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{\"lateArrival\":\"Drop\"}")]
    [InlineData("{\"lateArrival\":\"true\"}")]
    [InlineData("{\"lateArrival\":1}")]
    public void ParsePolicy_rejects_invalid(string json)
    {
        var ex = Assert.Throws<WfRuntimeException>(() => JoinLateArrivalGate.ParsePolicy(json));
        Assert.Contains(JoinLateArrivalGate.ReasonBadLateArrival, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ResolveAction_first_wave_always_allows()
    {
        Assert.Equal(
            JoinLateArrivalGate.LateArrivalAction.AllowCreate,
            JoinLateArrivalGate.ResolveAction("{\"lateArrival\":\"Reject\"}", hasCompletedJoin: false));
        Assert.Equal(
            JoinLateArrivalGate.LateArrivalAction.AllowCreate,
            JoinLateArrivalGate.ResolveAction("{\"lateArrival\":\"Ignore\"}", hasCompletedJoin: false));
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData("{}", 0)]
    [InlineData("{\"lateArrival\":\"Reenter\"}", 0)]
    [InlineData("{\"lateArrival\":\"Ignore\"}", 1)]
    [InlineData("{\"lateArrival\":\"Reject\"}", 2)]
    public void ResolveAction_after_completed(string? json, int expected)
    {
        Assert.Equal(expected, (int)JoinLateArrivalGate.ResolveAction(json, hasCompletedJoin: true));
    }

    [Fact]
    public void ApplyAction_Allow_returns_null()
    {
        var marked = false;
        var r = JoinLateArrivalGate.ApplyAction(
            JoinLateArrivalGate.LateArrivalAction.AllowCreate,
            () => marked = true);
        Assert.Null(r);
        Assert.False(marked);
    }

    [Fact]
    public void ApplyAction_Ignore_returns_FallBehind_and_marks()
    {
        var marked = false;
        var r = JoinLateArrivalGate.ApplyAction(
            JoinLateArrivalGate.LateArrivalAction.Ignore,
            () => marked = true);
        Assert.NotNull(r);
        Assert.Equal(NodeAutoExecutedStatus.FallBehindOfXOrJoin, r!.Status);
        Assert.True(marked);
    }

    [Fact]
    public void ApplyAction_Reject_returns_Failed_with_JoinAlreadyLeft()
    {
        var r = JoinLateArrivalGate.ApplyAction(
            JoinLateArrivalGate.LateArrivalAction.Reject,
            () => { });
        Assert.NotNull(r);
        Assert.Equal(NodeAutoExecutedStatus.Failed, r!.Status);
        Assert.Contains(JoinLateArrivalGate.ReasonJoinAlreadyLeft, r.Message ?? "", StringComparison.Ordinal);
    }

    [Fact]
    public void XOr_and_Reenter_wave_matrix()
    {
        // 首波 / Reenter 二波均 Allow；Ignore/Reject 仅在已 Completed 后生效
        Assert.Equal(0, (int)JoinLateArrivalGate.ResolveAction(null, false));
        Assert.Equal(0, (int)JoinLateArrivalGate.ResolveAction("{\"lateArrival\":\"Reenter\"}", true));
        Assert.Equal(1, (int)JoinLateArrivalGate.ResolveAction("{\"lateArrival\":\"Ignore\"}", true));
        Assert.Equal(2, (int)JoinLateArrivalGate.ResolveAction("{\"lateArrival\":\"Reject\"}", true));
    }
}
