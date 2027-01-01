using sailflow.nextStep;
using Xunit;

namespace sailflow.engine.tests;

public sealed class NextStepRouteMatchTests
{
    [Fact]
    public void Match_All_ignores_process_filters()
    {
        var opts = new NextStepRouteOptions { Match = NextStepMatch.All };
        Assert.True(NextStepRouteMatch.Matches(opts, null, null, null));
        Assert.True(NextStepRouteMatch.Matches(opts, "X", "id", "act"));
    }

    [Fact]
    public void Match_All_ProcessIds_still_filters()
    {
        var opts = new NextStepRouteOptions
        {
            Match = NextStepMatch.All,
            ProcessIds = new[] { "p-risk" }
        };
        Assert.True(NextStepRouteMatch.Matches(opts, "ANY", "p-risk", null));
        Assert.False(NextStepRouteMatch.Matches(opts, "ANY", "p-other", null));
        Assert.False(NextStepRouteMatch.Matches(opts, "ANY", null, null));
    }

    [Fact]
    public void Match_Whitelist_empty_process_dims_is_miss()
    {
        var opts = new NextStepRouteOptions { Match = NextStepMatch.Whitelist };
        Assert.False(NextStepRouteMatch.Matches(opts, "EXPENSE", "p1", null));
    }

    [Fact]
    public void Match_Whitelist_process_code_case_insensitive()
    {
        var opts = new NextStepRouteOptions
        {
            Match = NextStepMatch.Whitelist,
            ProcessCodes = new[] { "expense" }
        };
        Assert.True(NextStepRouteMatch.Matches(opts, "EXPENSE", null, null));
        Assert.False(NextStepRouteMatch.Matches(opts, "OTHER", null, null));
    }

    [Fact]
    public void Match_ProcessCodePatterns_regex()
    {
        var opts = new NextStepRouteOptions
        {
            Match = NextStepMatch.Whitelist,
            ProcessCodePatterns = new[] { "^FIN_.*" }
        };
        Assert.True(NextStepRouteMatch.Matches(opts, "FIN_PAY", null, null));
        Assert.False(NextStepRouteMatch.Matches(opts, "HR_LEAVE", null, null));
    }

    [Fact]
    public void Match_ActivityCodes_when_set()
    {
        var opts = new NextStepRouteOptions
        {
            Match = NextStepMatch.All,
            ActivityCodes = new[] { "dept_approve" }
        };
        Assert.True(NextStepRouteMatch.Matches(opts, "X", null, "dept_approve"));
        Assert.False(NextStepRouteMatch.Matches(opts, "X", null, "other"));
    }

    [Fact]
    public void Match_BizChannels_and_filter_even_when_Match_All()
    {
        var opts = new NextStepRouteOptions
        {
            Match = NextStepMatch.All,
            BizChannels = new[] { "ZhxtDangRisk" }
        };
        Assert.True(NextStepRouteMatch.Matches(opts, "ANY", null, null, "ZhxtDangRisk"));
        Assert.False(NextStepRouteMatch.Matches(opts, "ANY", null, null, "SailLeave"));
        Assert.False(NextStepRouteMatch.Matches(opts, "ANY", null, null, null));
    }

    [Fact]
    public void Match_Whitelist_BizChannels_only_without_process_dims()
    {
        var opts = new NextStepRouteOptions
        {
            Match = NextStepMatch.Whitelist,
            BizChannels = new[] { "ZhxtDangRisk" }
        };
        Assert.True(NextStepRouteMatch.Matches(opts, "ANY", "p1", null, "ZhxtDangRisk"));
        Assert.False(NextStepRouteMatch.Matches(opts, "ANY", "p1", null, "other"));
    }

    [Fact]
    public void Match_BizTypes_and_with_BizChannels()
    {
        var opts = new NextStepRouteOptions
        {
            Match = NextStepMatch.All,
            BizChannels = new[] { "ZhxtDangRisk" },
            BizTypes = new[] { "dangRisk" }
        };
        Assert.True(NextStepRouteMatch.Matches(opts, null, null, null, "ZhxtDangRisk", "dangRisk"));
        Assert.False(NextStepRouteMatch.Matches(opts, null, null, null, "ZhxtDangRisk", "leave"));
    }

    [Fact]
    public void Match_Whitelist_GroupCodes_only_without_process_dims()
    {
        var opts = new NextStepRouteOptions
        {
            Match = NextStepMatch.Whitelist,
            GroupCodes = new[] { "riskFamily" }
        };
        Assert.True(NextStepRouteMatch.Matches(
            opts, "ANY", "p1", null, bizChannel: null, bizType: null, groupCode: "riskFamily", appType: null));
        Assert.False(NextStepRouteMatch.Matches(
            opts, "ANY", "p1", null, null, null, "other", null));
        Assert.False(NextStepRouteMatch.Matches(
            opts, "ANY", "p1", null, null, null, null, null));
    }

    [Fact]
    public void Match_Whitelist_AppTypes_only_without_process_dims()
    {
        var opts = new NextStepRouteOptions
        {
            Match = NextStepMatch.Whitelist,
            AppTypes = new[] { "demo1" }
        };
        Assert.True(NextStepRouteMatch.Matches(
            opts, "ANY", "p1", null, null, null, null, "demo1"));
        Assert.False(NextStepRouteMatch.Matches(
            opts, "ANY", "p1", null, null, null, null, "other"));
    }
}
