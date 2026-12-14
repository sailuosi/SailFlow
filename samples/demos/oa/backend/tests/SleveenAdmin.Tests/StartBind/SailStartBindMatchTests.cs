using SleveenAdmin.Sailflow.Entity;
using SleveenAdmin.Sailflow.Service;

namespace SleveenAdmin.Tests.StartBind;

public class SailStartBindMatchTests
{
    [Fact]
    public void ParseQuery_Empty_And_LeadingQuestion()
    {
        Assert.Empty(SailStartBindMatch.ParseQuery(null));
        Assert.Empty(SailStartBindMatch.ParseQuery(""));
        Assert.Empty(SailStartBindMatch.ParseQuery("?"));
        var m = SailStartBindMatch.ParseQuery("?a=1&b=two");
        Assert.Equal("1", m["a"]);
        Assert.Equal("two", m["b"]);
    }

    [Fact]
    public void MatchQuery_Empty_Edge_Is_Wildcard()
    {
        Assert.True(SailStartBindMatch.MatchQuerySubset("", null));
        Assert.True(SailStartBindMatch.MatchQuerySubset(null, new Dictionary<string, string>()));
    }

    [Fact]
    public void MatchQuery_Subset_Requires_All_Keys()
    {
        var ctx = new Dictionary<string, string> { ["tier"] = "A", ["region"] = "north" };
        Assert.True(SailStartBindMatch.MatchQuerySubset("tier=A", ctx));
        Assert.True(SailStartBindMatch.MatchQuerySubset("tier=A&region=north", ctx));
        Assert.False(SailStartBindMatch.MatchQuerySubset("tier=A&region=south", ctx));
        Assert.False(SailStartBindMatch.MatchQuerySubset("tier=A&extra=1", ctx));
        Assert.False(SailStartBindMatch.MatchQuerySubset("tier=A", null));
    }

    [Fact]
    public void MatchQuery_Case_Insensitive()
    {
        var ctx = new Dictionary<string, string> { ["Tier"] = "a" };
        Assert.True(SailStartBindMatch.MatchQuerySubset("tier=A", ctx));
    }

    [Fact]
    public void FilterByOrg_Exact_Then_Public()
    {
        var edges = new[]
        {
            new SailStartBindEntity { OrgId = "u1", ProcessKey = "P1" },
            new SailStartBindEntity { OrgId = "", ProcessKey = "P0" },
            new SailStartBindEntity { OrgId = "u2", ProcessKey = "P2" }
        };

        var exact = SailStartBindMatch.FilterByOrg(edges, "u1", e => e.OrgId);
        Assert.Single(exact);
        Assert.Equal("P1", exact[0].ProcessKey);

        var publicFallback = SailStartBindMatch.FilterByOrg(edges, "u9", e => e.OrgId);
        Assert.Single(publicFallback);
        Assert.Equal("P0", publicFallback[0].ProcessKey);

        var emptyOrg = SailStartBindMatch.FilterByOrg(edges, "", e => e.OrgId);
        Assert.Single(emptyOrg);
        Assert.Equal("P0", emptyOrg[0].ProcessKey);
    }

    [Fact]
    public void MergeConditions_Request_Overrides_Default()
    {
        var merged = SailStartBindMatch.MergeConditions(
            "x=1&y=2",
            new Dictionary<string, string> { ["y"] = "9", ["z"] = "3" });
        Assert.Equal("1", merged["x"]);
        Assert.Equal("9", merged["y"]);
        Assert.Equal("3", merged["z"]);
    }

    [Fact]
    public void NormalizeContext_Merges_Query_And_Map()
    {
        var ctx = SailStartBindMatch.NormalizeContext(
            "a=1&b=2",
            new Dictionary<string, string> { ["b"] = "9", ["c"] = "3" });
        Assert.Equal("1", ctx["a"]);
        Assert.Equal("9", ctx["b"]);
        Assert.Equal("3", ctx["c"]);
    }
}
