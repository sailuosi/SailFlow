using sailflow.biz.Approval;
using sailflow.utils;
using sailflow.events;
using sailflow.hooks;
using Xunit;

namespace sailflow.engine.tests;

public sealed class SailApprovalLifecycleMapperTests
{
    [Theory]
    [InlineData(EventFireTypeEnum.OnProcessCompleted, null, SailApprovalLifecycleKind.None, null, null)]
    [InlineData(EventFireTypeEnum.OnProcessRejected, null, SailApprovalLifecycleKind.None, null, null)]
    [InlineData(EventFireTypeEnum.OnProcessClosed, null, SailApprovalLifecycleKind.None, null, null)]
    [InlineData(EventFireTypeEnum.OnProcessCanceled, null, SailApprovalLifecycleKind.None, null, null)]
    [InlineData(EventFireTypeEnum.OnProcessDiscarded, null, SailApprovalLifecycleKind.None, null, null)]
    [InlineData(EventFireTypeEnum.OnProcessTerminated, null, SailApprovalLifecycleKind.None, null, null)]
    [InlineData(EventFireTypeEnum.OnProcessWithdrawn, null, SailApprovalLifecycleKind.None, null, null)]
    public void Event_only_Q8_mapping(
        EventFireTypeEnum evt,
        ProcessStateEnum? state,
        SailApprovalLifecycleKind kind,
        string? outcome,
        ApprovalAbortKind? abort)
    {
        var d = SailApprovalLifecycleMapper.Map(evt, state);
        Assert.Equal(kind, d.Kind);
        Assert.Equal(outcome, d.Outcome);
        Assert.Equal(abort, d.AbortKind);
    }

    [Theory]
    [InlineData(EventFireTypeEnum.OnProcessCompleted, ProcessStateEnum.Completed, SailApprovalLifecycleKind.Finish, ApprovalOutcomeCodes.Approved)]
    [InlineData(EventFireTypeEnum.OnProcessRejected, ProcessStateEnum.Completed, SailApprovalLifecycleKind.None, null)]
    [InlineData(EventFireTypeEnum.OnProcessClosed, ProcessStateEnum.Completed, SailApprovalLifecycleKind.None, null)]
    [InlineData(EventFireTypeEnum.OnProcessContinued, ProcessStateEnum.Completed, SailApprovalLifecycleKind.None, null)]
    public void Dual_read_Completed_finish_or_dedupe(
        EventFireTypeEnum evt,
        ProcessStateEnum state,
        SailApprovalLifecycleKind kind,
        string outcome)
    {
        var d = SailApprovalLifecycleMapper.Map(evt, state);
        Assert.Equal(kind, d.Kind);
        Assert.Equal(outcome, d.Outcome);
    }

    [Fact]
    public void Completed_reject_operation_maps_rejected()
    {
        var d = SailApprovalLifecycleMapper.Map(
            EventFireTypeEnum.OnProcessCompleted,
            ProcessStateEnum.Completed,
            FlowOperation.Reject);
        Assert.Equal(SailApprovalLifecycleKind.Finish, d.Kind);
        Assert.Equal(ApprovalOutcomeCodes.Rejected, d.Outcome);
    }

    [Theory]
    [InlineData(EventFireTypeEnum.OnProcessTerminated, ProcessStateEnum.Terminated, ApprovalAbortKind.Terminate)]
    [InlineData(EventFireTypeEnum.OnProcessCanceled, ProcessStateEnum.Canceled, ApprovalAbortKind.Cancel)]
    [InlineData(EventFireTypeEnum.OnProcessDiscarded, ProcessStateEnum.Discarded, ApprovalAbortKind.Discard)]
    [InlineData(EventFireTypeEnum.OnProcessClosed, ProcessStateEnum.Running, ApprovalAbortKind.Close)]
    public void Dual_read_abort_states(EventFireTypeEnum evt, ProcessStateEnum state, ApprovalAbortKind abort)
    {
        var d = SailApprovalLifecycleMapper.Map(evt, state);
        Assert.Equal(SailApprovalLifecycleKind.Abort, d.Kind);
        Assert.Equal(abort, d.AbortKind);
    }

    [Theory]
    [InlineData(EventFireTypeEnum.OnProcessRejected, ProcessStateEnum.Running)]
    [InlineData(EventFireTypeEnum.OnProcessWithdrawn, ProcessStateEnum.Running)]
    [InlineData(EventFireTypeEnum.OnProcessSendBacked, ProcessStateEnum.Running)]
    public void Non_terminal_ignored(EventFireTypeEnum evt, ProcessStateEnum state)
    {
        var d = SailApprovalLifecycleMapper.Map(evt, state);
        Assert.Equal(SailApprovalLifecycleKind.None, d.Kind);
    }

    [Fact]
    public void Reversed_running_maps_reverse()
    {
        var d = SailApprovalLifecycleMapper.Map(EventFireTypeEnum.OnProcessReversed, ProcessStateEnum.Running);
        Assert.Equal(SailApprovalLifecycleKind.Reverse, d.Kind);
    }

    [Fact]
    public void SendBack_events_ignored_without_state()
    {
        var d = SailApprovalLifecycleMapper.Map(EventFireTypeEnum.OnProcessSendBacked, null);
        Assert.Equal(SailApprovalLifecycleKind.None, d.Kind);
    }
}
