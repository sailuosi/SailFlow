using sailflow.data;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>
/// F6 / 转办专题 §2.3：仅 DelegatedOut 可走委派回转；TransferredOut 等不得回转。
/// </summary>
public class DelegationReturnGuardTests
{
    [Fact]
    public void IsDelegationReturnSource_DelegatedOut_True()
    {
        var original = new TaskEntity { EndType = TaskEndTypes.DelegatedOut };
        Assert.True(TaskManager.IsDelegationReturnSource(original));
    }

    [Theory]
    [InlineData(TaskEndTypes.TransferredOut)]
    [InlineData(TaskEndTypes.SelfComplete)]
    [InlineData(TaskEndTypes.TakeOnTaken)]
    [InlineData(null)]
    [InlineData("")]
    public void IsDelegationReturnSource_NonDelegated_False(string? endType)
    {
        var original = new TaskEntity { EndType = endType };
        Assert.False(TaskManager.IsDelegationReturnSource(original));
    }

    [Fact]
    public void IsDelegationReturnSource_Null_False()
    {
        Assert.False(TaskManager.IsDelegationReturnSource(null!));
    }

    [Fact]
    public void IsDelegationReturnSource_CaseInsensitive()
    {
        var original = new TaskEntity { EndType = "delegatedout" };
        Assert.True(TaskManager.IsDelegationReturnSource(original));
    }
}
