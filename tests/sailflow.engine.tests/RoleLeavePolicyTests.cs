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
    public void Resolve_empty_returns_default()
    {
        Assert.Equal(RoleLeaveAction.Cancel, RoleLeavePolicy.Resolve(null, null).Assist);
        Assert.Equal(RoleLeaveAction.Keep, RoleLeavePolicy.Resolve("", "  ").Inform);
    }

    [Fact]
    public void Resolve_attributes()
    {
        var p = RoleLeavePolicy.Resolve("Keep", "Cancel");
        Assert.Equal(RoleLeaveAction.Keep, p.Assist);
        Assert.Equal(RoleLeaveAction.Cancel, p.Inform);
    }

    [Fact]
    public void Resolve_partial_attrs_merge_defaults()
    {
        var onlyAssist = RoleLeavePolicy.Resolve("Complete", null);
        Assert.Equal(RoleLeaveAction.Complete, onlyAssist.Assist);
        Assert.Equal(RoleLeaveAction.Keep, onlyAssist.Inform);

        var onlyInform = RoleLeavePolicy.Resolve(null, "Complete");
        Assert.Equal(RoleLeaveAction.Cancel, onlyInform.Assist);
        Assert.Equal(RoleLeaveAction.Complete, onlyInform.Inform);
    }

    [Fact]
    public void Resolve_illegal_token_falls_back_per_key()
    {
        var p = RoleLeavePolicy.Resolve("Foo", "complete");
        Assert.Equal(RoleLeaveAction.Cancel, p.Assist);
        Assert.Equal(RoleLeaveAction.Complete, p.Inform);
    }

    [Fact]
    public void TryValidate()
    {
        Assert.Null(RoleLeavePolicy.TryValidate(null, null));
        Assert.Null(RoleLeavePolicy.TryValidate("Cancel", "Keep"));
        Assert.Contains("assist", RoleLeavePolicy.TryValidate("Nope", null)!);
        Assert.Contains("inform", RoleLeavePolicy.TryValidate(null, "Foo")!);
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
