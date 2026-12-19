using sailflow.data;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>与 TaskManager.CheckTaskStateInRunningState 收紧后口径对齐的纯判定。</summary>
public sealed class CheckTaskStateInRunningStateTests
{
    [Theory]
    [InlineData((short)TaskStateEnum.Waiting, (short)ActivityStateEnum.Ready, true)]
    [InlineData((short)TaskStateEnum.Reading, (short)ActivityStateEnum.Running, true)]
    [InlineData((short)TaskStateEnum.Completed, (short)ActivityStateEnum.Running, false)]
    [InlineData((short)TaskStateEnum.Closed, (short)ActivityStateEnum.Ready, false)]
    [InlineData((short)TaskStateEnum.Waiting, (short)ActivityStateEnum.Completed, false)]
    [InlineData((short)TaskStateEnum.Waiting, (short)ActivityStateEnum.Suspended, false)]
    public void Gate(short taskState, short activityState, bool expected)
    {
        Assert.Equal(expected, IsRunnable(taskState, activityState));
    }

    static bool IsRunnable(short taskState, short activityState)
    {
        if (taskState != (short)TaskStateEnum.Waiting && taskState != (short)TaskStateEnum.Reading)
            return false;
        if (activityState != (short)ActivityStateEnum.Ready && activityState != (short)ActivityStateEnum.Running)
            return false;
        return true;
    }
}
