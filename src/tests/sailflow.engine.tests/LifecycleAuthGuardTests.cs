using sailflow.data;
using sailflow.result;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

public sealed class LifecycleAuthGuardTests
{
    static ProcessInstanceEntity Pi(string piId = "pi1", string starter = "starter")
        => new() { ProcessInstanceId = piId, CreatedUserId = starter };

    static TaskEntity OpenTask(
        string signId,
        string piId = "pi1",
        short state = (short)TaskStateEnum.Waiting)
        => new()
        {
            TaskId = "t1",
            SignId = signId,
            ProcessInstanceId = piId,
            TaskState = state
        };

    [Fact]
    public void AdminOps_allows_without_pi()
    {
        var result = WfExecutedResult.Default();
        Assert.True(LifecycleAuthGuard.TryAllowCore(
            sail: null,
            userId: "anyone",
            adminOps: true,
            processInstance: null,
            processInstanceId: null,
            task: null,
            result));
        Assert.NotEqual(WfExecutedStatus.Exception, result.Status);
    }

    [Fact]
    public void Starter_allows_without_task()
    {
        var result = WfExecutedResult.Default();
        Assert.True(LifecycleAuthGuard.TryAllowCore(
            sail: null,
            userId: "starter",
            adminOps: false,
            processInstance: Pi(),
            processInstanceId: "pi1",
            task: null,
            result));
    }

    [Fact]
    public void Open_assignee_allows_suspend_style()
    {
        var result = WfExecutedResult.Default();
        Assert.True(LifecycleAuthGuard.TryAllowCore(
            sail: null,
            userId: "assignee",
            adminOps: false,
            processInstance: Pi(),
            processInstanceId: "pi1",
            task: OpenTask("assignee"),
            result));
    }

    [Fact]
    public void Reading_assignee_allows()
    {
        var result = WfExecutedResult.Default();
        Assert.True(LifecycleAuthGuard.TryAllowCore(
            sail: null,
            userId: "assignee",
            adminOps: false,
            processInstance: Pi(),
            processInstanceId: "pi1",
            task: OpenTask("assignee", state: (short)TaskStateEnum.Reading),
            result));
    }

    [Fact]
    public void Stranger_denied()
    {
        var result = WfExecutedResult.Default();
        Assert.False(LifecycleAuthGuard.TryAllowCore(
            sail: null,
            userId: "other",
            adminOps: false,
            processInstance: Pi(),
            processInstanceId: "pi1",
            task: null,
            result));
        Assert.Equal(WfExecutedStatus.Exception, result.Status);
        Assert.Equal(WfExceptionType.Lifecycle_NotAuthorized, result.ExceptionType);
    }

    [Fact]
    public void Closed_task_denied()
    {
        var result = WfExecutedResult.Default();
        Assert.False(LifecycleAuthGuard.TryAllowCore(
            sail: null,
            userId: "assignee",
            adminOps: false,
            processInstance: Pi(),
            processInstanceId: "pi1",
            task: OpenTask("assignee", state: (short)TaskStateEnum.Completed),
            result));
        Assert.Equal(WfExceptionType.Lifecycle_NotAuthorized, result.ExceptionType);
    }

    [Fact]
    public void Cross_pi_task_denied()
    {
        var result = WfExecutedResult.Default();
        Assert.False(LifecycleAuthGuard.TryAllowCore(
            sail: null,
            userId: "assignee",
            adminOps: false,
            processInstance: Pi("pi1"),
            processInstanceId: "pi1",
            task: OpenTask("assignee", piId: "pi-other"),
            result));
        Assert.Equal(WfExceptionType.Lifecycle_NotAuthorized, result.ExceptionType);
    }

    [Fact]
    public void Discard_without_pi_denies_non_admin()
    {
        var result = WfExecutedResult.Default();
        Assert.False(LifecycleAuthGuard.TryAllowCore(
            sail: null,
            userId: "starter",
            adminOps: false,
            processInstance: null,
            processInstanceId: null,
            task: OpenTask("starter"),
            result));
        Assert.Equal(WfExceptionType.Lifecycle_NotAuthorized, result.ExceptionType);
    }

    [Fact]
    public void RejectTerminate_style_mine_via_TaskOwnershipGuard()
    {
        var result = WfExecutedResult.Default();
        var tv = new TaskViewEntity { TaskId = "t1", SignId = "u1" };
        Assert.True(TaskOwnershipGuard.TryAllowMineOrAdmin(
            sail: null,
            taskView: tv,
            userId: "u1",
            adminOps: false,
            result,
            WfExceptionType.Lifecycle_NotAuthorized,
            "denied"));
    }

    [Fact]
    public void RejectTerminate_style_stranger_denied()
    {
        var result = WfExecutedResult.Default();
        var tv = new TaskViewEntity { TaskId = "t1", SignId = "owner" };
        Assert.False(TaskOwnershipGuard.TryAllowMineOrAdmin(
            sail: null,
            taskView: tv,
            userId: "other",
            adminOps: false,
            result,
            WfExceptionType.Lifecycle_NotAuthorized,
            "denied"));
        Assert.Equal(WfExceptionType.Lifecycle_NotAuthorized, result.ExceptionType);
    }
}
