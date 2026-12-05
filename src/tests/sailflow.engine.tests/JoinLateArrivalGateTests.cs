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
}
