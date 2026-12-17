using sailflow.hooks;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>
/// P2-R1-2：VoteSubmit 无独立 FlowOperation，宿主入口须映射 RunProcess；
/// 沟通硬锁以 Run 为准，Workbench 按钮别名由引擎统一提供。
/// </summary>
public sealed class ConsultPendingGuardTests
{
    [Fact]
    public void Run_is_locked_so_VoteSubmit_via_RunProcess_is_guarded()
    {
        Assert.True(ConsultPendingGuard.IsOperationLocked(FlowOperation.Run));
    }

    [Theory]
    [InlineData("VoteSubmit")]
    [InlineData("Approve")]
    [InlineData("votesubmit")]
    [InlineData("approve")]
    public void Workbench_VoteSubmit_and_Approve_are_locked_as_Run(string buttonId)
    {
        Assert.True(ConsultPendingGuard.IsWorkbenchButtonLocked(buttonId));
    }

    [Theory]
    [InlineData("Reject")]
    [InlineData("SendBack")]
    [InlineData("SignForward")]
    [InlineData("Transfer")]
    [InlineData("Delegate")]
    [InlineData("TakeOn")]
    [InlineData("AddAssignee")]
    [InlineData("AddAssist")]
    [InlineData("AddInform")]
    [InlineData("ChangeAssignee")]
    [InlineData("RemoveAssignee")]
    [InlineData("Revise")]
    [InlineData("Resend")]
    [InlineData("Jump")]
    [InlineData("Close")]
    public void Workbench_advance_buttons_are_locked(string buttonId)
    {
        Assert.True(ConsultPendingGuard.IsWorkbenchButtonLocked(buttonId));
    }

    [Theory]
    [InlineData("Consult")]
    [InlineData("Acknowledge")]
    [InlineData("RecallConsult")]
    [InlineData("Urge")]
    [InlineData("Copyto")]
    [InlineData("")]
    [InlineData(null)]
    public void Workbench_consult_side_and_urge_are_not_locked(string? buttonId)
    {
        Assert.False(ConsultPendingGuard.IsWorkbenchButtonLocked(buttonId));
    }

    [Fact]
    public void LockedOperations_excludes_Acknowledge_and_RecallConsult()
    {
        Assert.False(ConsultPendingGuard.IsOperationLocked(FlowOperation.Acknowledge));
        Assert.False(ConsultPendingGuard.IsOperationLocked(FlowOperation.RecallConsult));
        Assert.False(ConsultPendingGuard.IsOperationLocked(FlowOperation.Consult));
        Assert.False(ConsultPendingGuard.IsOperationLocked(FlowOperation.Urge));
    }
}
