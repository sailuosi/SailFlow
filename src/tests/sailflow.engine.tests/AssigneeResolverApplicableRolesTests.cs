using sailflow.assignee;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

public class AssigneeResolverApplicableRolesTests
{
    sealed class StubResolver : IAssigneeResolver
    {
        public string Type { get; }
        public IReadOnlyList<int>? ApplicableRoles { get; }
        public StubResolver(string type, IReadOnlyList<int>? roles = null)
        {
            Type = type;
            ApplicableRoles = roles;
        }

        public PerformerList Resolve(AssigneeResolveContext ctx) => new();
    }

    [Fact]
    public void Default_applies_to_all_roles()
    {
        var reg = new AssigneeCapabilityRegistry();
        reg.Register(new StubResolver("AnyScope"));
        Assert.True(reg.TryGetResolver("AnyScope", (int)AssigneeRoleEnum.Host, out _));
        Assert.True(reg.TryGetResolver("AnyScope", (int)AssigneeRoleEnum.Assist, out _));
        Assert.True(reg.TryGetResolver("AnyScope", (int)AssigneeRoleEnum.Inform, out _));
    }

    [Fact]
    public void Explicit_register_roles_filter_lookup()
    {
        var reg = new AssigneeCapabilityRegistry();
        reg.Register(new StubResolver("AssistOnly"), (int)AssigneeRoleEnum.Assist);
        Assert.False(reg.TryGetResolver("AssistOnly", (int)AssigneeRoleEnum.Host, out _));
        Assert.True(reg.TryGetResolver("AssistOnly", (int)AssigneeRoleEnum.Assist, out _));
        Assert.False(reg.TryGetResolver("AssistOnly", (int)AssigneeRoleEnum.Inform, out _));
    }

    [Fact]
    public void Property_ApplicableRoles_filters()
    {
        var reg = new AssigneeCapabilityRegistry();
        reg.Register(new StubResolver("HostOnly", new[] { (int)AssigneeRoleEnum.Host }));
        Assert.True(reg.TryGetResolver("HostOnly", null, out _));
        Assert.False(reg.TryGetResolver("HostOnly", (int)AssigneeRoleEnum.Assist, out _));
    }
}
