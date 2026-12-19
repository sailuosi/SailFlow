using Xunit;

namespace sailflow.engine.tests;

/// <summary>中间定时 Go：DueAt 为到期时刻，未到期应拒绝。</summary>
public sealed class TimerDueAtGateTests
{
    [Fact]
    public void Due_in_future_must_block()
    {
        Assert.True(ShouldBlock(DateTime.UtcNow.AddMinutes(5), DateTime.UtcNow));
    }

    [Fact]
    public void Due_in_past_must_allow()
    {
        Assert.False(ShouldBlock(DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow));
    }

    [Fact]
    public void Null_due_must_block()
    {
        Assert.True(ShouldBlock(null, DateTime.UtcNow));
    }

    /// <summary>与 NodeMediatorInterTimerGo 口径一致。</summary>
    static bool ShouldBlock(DateTime? dueAt, DateTime utcNow)
        => dueAt == null || dueAt.Value > utcNow;
}
