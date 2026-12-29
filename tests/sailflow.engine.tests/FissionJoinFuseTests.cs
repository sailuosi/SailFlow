using sailflow.data;
using sailflow.run;
using Xunit;

namespace sailflow.engine.tests;

public sealed class FissionJoinFuseTests
{
    [Theory]
    [InlineData(FissionRuntime.StateInPack, true)]
    [InlineData(FissionRuntime.StateReleased, true)]
    [InlineData(FissionRuntime.StateRejected, false)]
    [InlineData(FissionRuntime.StateCancelled, false)]
    [InlineData(FissionRuntime.StateReturned, false)]
    [InlineData(FissionRuntime.StatePassedHold, false)]
    public void Reverse_reopens_only_passed_rows_of_completed_pack(string state, bool expected)
        => Assert.Equal(expected, FissionRuntime.CanReopenPassed(state));

    [Fact]
    public void Reject_shrinks_live_count()
    {
        var items = new[]
        {
            new FissionItemEntity { State = FissionRuntime.StateInPack },
            new FissionItemEntity { State = FissionRuntime.StatePassedHold },
            new FissionItemEntity { State = FissionRuntime.StateRejected },
            new FissionItemEntity { State = FissionRuntime.StateCancelled }
        };
        Assert.Equal(2, FissionRuntime.LiveCountOf(items));
        Assert.Equal(1, FissionRuntime.ArrivedCountOf(items));
    }

    [Fact]
    public void WaitAll_holds_until_arrived_matches_live()
    {
        var items = new[]
        {
            new FissionItemEntity { State = FissionRuntime.StatePassedHold },
            new FissionItemEntity { State = FissionRuntime.StateReturned }
        };
        Assert.True(FissionRuntime.ArrivedCountOf(items) < FissionRuntime.LiveCountOf(items));
        items[1].State = FissionRuntime.StatePassedHold;
        Assert.Equal(FissionRuntime.LiveCountOf(items), FissionRuntime.ArrivedCountOf(items));
    }

    [Fact]
    public void Auto_fuse_requires_same_activity_and_open_or_hold()
    {
        Assert.True(FissionRuntime.CanAutoFuse("ActA", "ActA", peerOpenOrHold: true));
        Assert.False(FissionRuntime.CanAutoFuse("ActA", "ActA", peerOpenOrHold: false));
        Assert.False(FissionRuntime.CanAutoFuse("ActA", "ActB", peerOpenOrHold: true));
        Assert.False(FissionRuntime.CanAutoFuse("ActA", "", peerOpenOrHold: true));
    }

    [Fact]
    public void PartialRelease_is_releasable_when_any_arrived()
    {
        Assert.True(FissionRuntime.IsJoinReleasable(
            FissionRuntime.PolicyPartialRelease, "100%", FissionRuntime.RemainderPartialRelease,
            joinReleased: false, arrived: 1, live: 4));
        Assert.False(FissionRuntime.IsJoinReleasable(
            FissionRuntime.PolicyWaitAll, "100%", FissionRuntime.RemainderPartialRelease,
            joinReleased: false, arrived: 3, live: 4));
    }

    [Fact]
    public void Threshold_half_releases_before_all_arrive()
    {
        Assert.True(FissionRuntime.ThresholdSatisfied("50%", arrived: 2, live: 4));
        Assert.False(FissionRuntime.ThresholdSatisfied("50%", arrived: 1, live: 4));
        Assert.True(FissionRuntime.IsJoinReleasable(
            FissionRuntime.PolicyThreshold, "2", FissionRuntime.RemainderPartialRelease,
            joinReleased: false, arrived: 2, live: 4));
        Assert.True(FissionRuntime.IsJoinReleasable(
            FissionRuntime.PolicyThreshold, "50%", FissionRuntime.RemainderPartialRelease,
            joinReleased: true, arrived: 1, live: 2));
    }

    [Fact]
    public void Frozen_passed_row_is_not_handleable()
    {
        var frozen = new FissionItemEntity { State = FissionRuntime.StatePassedHold, Frozen = 1 };
        var returning = new FissionItemEntity { State = FissionRuntime.StateInPack, Frozen = 0 };
        Assert.True(FissionRuntime.IsFrozenItem(frozen));
        Assert.False(FissionRuntime.IsFrozenItem(returning));
        Assert.False(FissionRuntime.IsFrozenItem(new FissionItemEntity { State = FissionRuntime.StateInPack, Frozen = 1 }));
        Assert.False(FissionRuntime.IsTerminalState(frozen.State));
    }
}
