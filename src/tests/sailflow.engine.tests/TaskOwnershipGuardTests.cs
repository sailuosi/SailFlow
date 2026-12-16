using sailflow.data;
using sailflow.result;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

public sealed class TaskOwnershipGuardTests
{
    [Fact]
    public void AdminOps_allows_without_task()
    {
        var result = WfExecutedResult.Default();
        Assert.True(TaskOwnershipGuard.TryAllowMineOrAdmin(
            sail: null,
            taskView: null,
            userId: "u1",
            adminOps: true,
            result,
            "NotMine",
            "denied"));
        Assert.NotEqual(WfExecutedStatus.Exception, result.Status);
    }

    [Fact]
    public void Starter_allows_when_flag_set()
    {
        var result = WfExecutedResult.Default();
        Assert.True(TaskOwnershipGuard.TryAllowMineOrAdmin(
            sail: null,
            taskView: null,
            userId: "starter",
            adminOps: false,
            result,
            "NotMine",
            "denied",
            allowStarter: true,
            starterUserId: "starter"));
    }

    [Fact]
    public void Stranger_denied()
    {
        var result = WfExecutedResult.Default();
        Assert.False(TaskOwnershipGuard.TryAllowMineOrAdmin(
            sail: null,
            taskView: null,
            userId: "other",
            adminOps: false,
            result,
            "NotMine",
            "denied",
            allowStarter: true,
            starterUserId: "starter"));
        Assert.Equal(WfExecutedStatus.Exception, result.Status);
        Assert.Equal("NotMine", result.ExceptionType);
    }

    [Fact]
    public void Matching_SignId_allows()
    {
        var result = WfExecutedResult.Default();
        var tv = new TaskViewEntity { TaskId = "t1", SignId = "U1" };
        Assert.True(TaskOwnershipGuard.TryAllowMineOrAdmin(
            sail: null,
            taskView: tv,
            userId: "u1",
            adminOps: false,
            result,
            "NotMine",
            "denied"));
    }
}
