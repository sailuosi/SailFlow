using sailflow.hooks;
using Xunit;

namespace sailflow.engine.tests;

public sealed class FlowCapabilityMatchTests
{
    [Fact]
    public void MatchesProcess_All_ignores_filters()
    {
        Assert.True(FlowCapabilityMatch.MatchesProcess(
            HookMatch.All, null, null, processCode: null, processId: null));
        Assert.True(FlowCapabilityMatch.MatchesProcess(
            HookMatch.All, new[] { "X" }, null, processCode: "Y", processId: null));
    }

    [Fact]
    public void MatchesProcess_Whitelist_requires_code_or_id()
    {
        Assert.False(FlowCapabilityMatch.MatchesProcess(
            HookMatch.Whitelist, null, null, "EXPENSE", "p1"));

        Assert.True(FlowCapabilityMatch.MatchesProcess(
            HookMatch.Whitelist, new[] { "expense" }, null, "EXPENSE", null));

        Assert.True(FlowCapabilityMatch.MatchesProcess(
            HookMatch.Whitelist, null, new[] { "P-99" }, null, "p-99"));

        Assert.False(FlowCapabilityMatch.MatchesProcess(
            HookMatch.Whitelist, new[] { "A" }, null, "B", null));
    }

    [Fact]
    public void MatchesActivity_respects_whitelist()
    {
        Assert.True(FlowCapabilityMatch.MatchesActivity(null, "any"));
        Assert.True(FlowCapabilityMatch.MatchesActivity(Array.Empty<string>(), "any"));

        Assert.True(FlowCapabilityMatch.MatchesActivity(new[] { "approve" }, "Approve"));
        Assert.False(FlowCapabilityMatch.MatchesActivity(new[] { "approve" }, null));
        Assert.False(FlowCapabilityMatch.MatchesActivity(new[] { "approve" }, "submit"));
    }

    [Fact]
    public void MatchesProcess_Whitelist_allows_pass_when_biz_or_definition_filter()
    {
        Assert.False(FlowCapabilityMatch.MatchesProcess(
            HookMatch.Whitelist, null, null, "EXPENSE", "p1"));

        Assert.True(FlowCapabilityMatch.MatchesProcess(
            HookMatch.Whitelist, null, null, "EXPENSE", "p1",
            allowProcessPassWhenNoProcessFilter: true));
    }

    [Fact]
    public void MatchesOptionalList_GroupCodes_semantics()
    {
        Assert.True(FlowCapabilityMatch.MatchesOptionalList(null, null));
        Assert.True(FlowCapabilityMatch.MatchesOptionalList(Array.Empty<string>(), "x"));
        Assert.True(FlowCapabilityMatch.MatchesOptionalList(new[] { "riskFamily" }, "riskFamily"));
        Assert.False(FlowCapabilityMatch.MatchesOptionalList(new[] { "riskFamily" }, null));
        Assert.False(FlowCapabilityMatch.MatchesOptionalList(new[] { "riskFamily" }, "other"));
    }

    [Fact]
    public void HasBizOrDefinitionFilter_detects_group_and_app()
    {
        Assert.False(FlowCapabilityMatch.HasBizOrDefinitionFilter(null, null, null, null));
        Assert.True(FlowCapabilityMatch.HasBizOrDefinitionFilter(null, null, new[] { "g" }, null));
        Assert.True(FlowCapabilityMatch.HasBizOrDefinitionFilter(null, null, null, new[] { "a" }));
        Assert.True(FlowCapabilityMatch.HasBizOrDefinitionFilter(new[] { "ch" }, null, null, null));
    }
}
