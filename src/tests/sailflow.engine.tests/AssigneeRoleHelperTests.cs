using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

public class AssigneeRoleHelperTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    public void IsHost_int(int? role, bool expected)
        => Assert.Equal(expected, AssigneeRoleHelper.IsHost(role));

    [Theory]
    [InlineData(null, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    public void IsApprover_int_compat(int? role, bool expected)
        => Assert.Equal(expected, AssigneeRoleHelper.IsApprover(role));

    [Theory]
    [InlineData(null, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void IsAssist_int(int? role, bool expected)
        => Assert.Equal(expected, AssigneeRoleHelper.IsAssist(role));

    [Theory]
    [InlineData(null, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void IsParticipant_int_compat(int? role, bool expected)
        => Assert.Equal(expected, AssigneeRoleHelper.IsParticipant(role));

    [Theory]
    [InlineData(null, false)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void IsInform_int(int? role, bool expected)
        => Assert.Equal(expected, AssigneeRoleHelper.IsInform(role));

    [Theory]
    [InlineData(null, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    public void CanAdvance_int(int? role, bool expected)
        => Assert.Equal(expected, AssigneeRoleHelper.CanAdvance(role));

    [Theory]
    [InlineData(null, true)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void CanComment_int(int? role, bool expected)
        => Assert.Equal(expected, AssigneeRoleHelper.CanComment(role));

    [Theory]
    [InlineData(null, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    public void EntersLeaveSeats_int(int? role, bool expected)
        => Assert.Equal(expected, AssigneeRoleHelper.EntersLeaveSeats(role));

    [Fact]
    public void Enum_codes()
    {
        Assert.Equal(0, (int)AssigneeRoleEnum.Host);
        Assert.Equal(0, (int)AssigneeRoleEnum.Approver);
        Assert.Equal(1, (int)AssigneeRoleEnum.Assist);
        Assert.Equal(1, (int)AssigneeRoleEnum.Participant);
        Assert.Equal(2, (int)AssigneeRoleEnum.Inform);
    }
}
