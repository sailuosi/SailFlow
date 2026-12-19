using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>流程状态为互斥枚举：按位或门禁会把 Completed 误当成可 Resume。</summary>
public sealed class ProcessStateGateTests
{
    [Fact]
    public void Legacy_Resume_bitwise_allows_Completed()
    {
        // 旧 bug：(Completed | Suspended) == Suspended → true
        Assert.True(
            (ProcessStateEnum.Completed | ProcessStateEnum.Suspended) == ProcessStateEnum.Suspended);
        Assert.False(AllowsResume(ProcessStateEnum.Completed));
    }

    [Fact]
    public void Legacy_Complete_bitwise_allows_NotStart()
    {
        Assert.True(
            (ProcessStateEnum.NotStart | ProcessStateEnum.Running) == ProcessStateEnum.Running);
        Assert.False(AllowsCompleteOrSuspend(ProcessStateEnum.NotStart));
    }

    [Fact]
    public void Resume_gate_only_Suspended()
    {
        Assert.True(AllowsResume(ProcessStateEnum.Suspended));
        Assert.False(AllowsResume(ProcessStateEnum.Completed));
        Assert.False(AllowsResume(ProcessStateEnum.Running));
        Assert.False(AllowsResume(ProcessStateEnum.Ready));
        Assert.False(AllowsResume(ProcessStateEnum.NotStart));
    }

    [Fact]
    public void Complete_and_Suspend_gate_only_Running()
    {
        Assert.True(AllowsCompleteOrSuspend(ProcessStateEnum.Running));
        Assert.False(AllowsCompleteOrSuspend(ProcessStateEnum.Ready));
        Assert.False(AllowsCompleteOrSuspend(ProcessStateEnum.Suspended));
        Assert.False(AllowsCompleteOrSuspend(ProcessStateEnum.Completed));
        Assert.False(AllowsCompleteOrSuspend(ProcessStateEnum.NotStart));
    }

    static bool AllowsResume(ProcessStateEnum state) => state == ProcessStateEnum.Suspended;

    static bool AllowsCompleteOrSuspend(ProcessStateEnum state) => state == ProcessStateEnum.Running;
}
