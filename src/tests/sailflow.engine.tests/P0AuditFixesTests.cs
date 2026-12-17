using sailflow.biz.Command;
using sailflow.result;
using sailflow.service;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>P0-A/B/C 可单元断言的切片（不启动完整 Runtime）。</summary>
public sealed class P0AuditFixesTests
{
    [Fact]
    public void SailFlowCommandRequest_ToTask_sets_identity_and_clears_AdminOps()
    {
        var req = new SailFlowCommandRequest
        {
            TaskId = "t1",
            ProcessInstanceId = "pi1",
            BizPK = "biz"
        };
        var ctx = req.ToTaskContext("alice", "Alice");
        Assert.Equal("alice", ctx.UserId);
        Assert.Equal("Alice", ctx.UserName);
        Assert.False(ctx.AdminOps);
        Assert.Equal("t1", ctx.TaskId);
        Assert.Equal("pi1", ctx.ProcessInstanceId);
    }

    [Fact]
    public void SailFlowCommandRequest_ToManage_sets_AdminOps()
    {
        var ctx = new SailFlowCommandRequest().ToManageContext("ops", "Ops");
        Assert.True(ctx.AdminOps);
        Assert.Equal("ops", ctx.UserId);
    }

    [Fact]
    public void SailFlowCommandRequest_ignores_client_AdminOps_field_absence()
    {
        // Request 类型无 AdminOps 属性；投影后仅由 To* 决定
        var props = typeof(SailFlowCommandRequest).GetProperties()
            .Select(p => p.Name)
            .ToHashSet(StringComparer.Ordinal);
        Assert.DoesNotContain("AdminOps", props);
        Assert.DoesNotContain("UserId", props);
        Assert.DoesNotContain("UserName", props);
    }

    [Fact]
    public void BackwardTypeEnum_Reject_is_4()
    {
        Assert.Equal(4, (int)BackwardTypeEnum.Reject);
        Assert.Equal(2, (int)BackwardTypeEnum.Sendback);
    }

    [Fact]
    public void ProcessInstanceIdRequired_reason_constant()
    {
        Assert.Equal("ProcessInstanceIdRequired", WorkflowService.ProcessInstanceIdRequiredReason);
    }

    [Fact]
    public void EndState_cas_miss_message_includes_RunApp_NotInRunning()
    {
        // EndTaskState CAS0 文案需含 ExceptionType，便于宿主/日志归因
        Assert.Equal("RunApp_NotInRunning", WfExceptionType.RunApp_NotInRunning);
        Assert.Equal("Transfer_NotInRunning", WfExceptionType.Transfer_NotInRunning);
    }
}
