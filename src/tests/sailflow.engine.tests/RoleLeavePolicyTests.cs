using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

public class RoleLeavePolicyTests
{
    [Fact]
    public void Default_is_assist_Cancel_inform_Keep()
    {
        var p = RoleLeavePolicy.Default;
        Assert.Equal(RoleLeaveAction.Cancel, p.Assist);
        Assert.Equal(RoleLeaveAction.Keep, p.Inform);
        Assert.Equal(RoleLeaveAction.Cancel, p.ForAssist());
        Assert.Equal(RoleLeaveAction.Keep, p.ForInform());
    }

    [Fact]
    public void Parse_empty_returns_default()
    {
        Assert.Equal(RoleLeaveAction.Cancel, RoleLeavePolicy.Parse(null).Assist);
        Assert.Equal(RoleLeaveAction.Keep, RoleLeavePolicy.Parse("").Inform);
        Assert.Equal(RoleLeaveAction.Keep, RoleLeavePolicy.Parse("  ").Inform);
    }

    [Fact]
    public void Parse_overrides_both()
    {
        var p = RoleLeavePolicy.Parse("{\"assist\":\"Keep\",\"inform\":\"Cancel\"}");
        Assert.Equal(RoleLeaveAction.Keep, p.Assist);
        Assert.Equal(RoleLeaveAction.Cancel, p.Inform);
    }

    [Fact]
    public void Parse_partial_merges_defaults()
    {
        var onlyAssist = RoleLeavePolicy.Parse("{\"assist\":\"Complete\"}");
        Assert.Equal(RoleLeaveAction.Complete, onlyAssist.Assist);
        Assert.Equal(RoleLeaveAction.Keep, onlyAssist.Inform);

        var onlyInform = RoleLeavePolicy.Parse("{\"inform\":\"Complete\"}");
        Assert.Equal(RoleLeaveAction.Cancel, onlyInform.Assist);
        Assert.Equal(RoleLeaveAction.Complete, onlyInform.Inform);
    }

    [Fact]
    public void Parse_case_insensitive_and_bad_key_falls_back()
    {
        var p = RoleLeavePolicy.Parse("{\"Assist\":\"complete\",\"inform\":\"Foo\"}");
        Assert.Equal(RoleLeaveAction.Complete, p.Assist);
        Assert.Equal(RoleLeaveAction.Keep, p.Inform);
    }

    [Fact]
    public void Parse_bad_json_returns_default()
    {
        var p = RoleLeavePolicy.Parse("{not-json");
        Assert.Equal(RoleLeaveAction.Cancel, p.Assist);
        Assert.Equal(RoleLeaveAction.Keep, p.Inform);
    }

    [Fact]
    public void TryValidate_rejects_illegal_enum()
    {
        Assert.Null(RoleLeavePolicy.TryValidate(null));
        Assert.Null(RoleLeavePolicy.TryValidate(""));
        Assert.Null(RoleLeavePolicy.TryValidate("{\"assist\":\"Cancel\",\"inform\":\"Keep\"}"));
        Assert.Contains("inform", RoleLeavePolicy.TryValidate("{\"inform\":\"Foo\"}")!);
        Assert.Contains("assist", RoleLeavePolicy.TryValidate("{\"assist\":\"Nope\"}")!);
        Assert.Contains("JSON", RoleLeavePolicy.TryValidate("{bad"));
    }

    [Fact]
    public void Tokens_roundtrip()
    {
        Assert.True(RoleLeavePolicy.TryParseActionToken("Cancel", out var c));
        Assert.Equal(RoleLeaveAction.Cancel, c);
        Assert.Equal("Complete", RoleLeavePolicy.ToToken(RoleLeaveAction.Complete));
        Assert.Equal("Keep", RoleLeavePolicy.ToToken(RoleLeaveAction.Keep));
    }

    [Fact]
    public void ActivityAutoCompleted_end_type_exists()
    {
        Assert.Equal("ActivityAutoCompleted", TaskEndTypes.ActivityAutoCompleted);
        Assert.Equal("ActivityCancelled", TaskEndTypes.ActivityCancelled);
    }
}
