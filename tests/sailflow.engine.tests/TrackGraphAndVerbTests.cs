using System.Collections.Generic;
using sailflow.data;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

public sealed class TrackGraphAndVerbTests
{
    [Fact]
    public void IsGraphTrack_requires_transition_type()
    {
        Assert.False(TrackKinds.IsGraphTrack(null));
        Assert.False(TrackKinds.IsGraphTrack(new TrackEntity { TrackKind = TrackKinds.Transition }));
        Assert.False(TrackKinds.IsGraphTrack(new TrackEntity
        {
            TrackKind = TrackKinds.Opinion,
            TransitionType = null
        }));
        Assert.False(TrackKinds.IsGraphTrack(new TrackEntity
        {
            TrackKind = TrackKinds.Assignee,
            TransitionType = (byte)TransitionTypeEnum.Forward
        }));
        Assert.True(TrackKinds.IsGraphTrack(new TrackEntity
        {
            TrackKind = TrackKinds.Transition,
            TransitionType = (byte)TransitionTypeEnum.Forward
        }));
        Assert.True(TrackKinds.IsGraphTrack(new TrackEntity
        {
            TransitionType = (byte)TransitionTypeEnum.Loop
        }));
    }

    [Fact]
    public void Opinion_and_no_edge_rows_are_not_graph_hops()
    {
        var hops = TrackKinds.GraphTracks(new[]
        {
            new TrackEntity
            {
                TrackKind = TrackKinds.Opinion,
                FromActInstanceId = "a1",
                ToActInstanceId = "a1"
            },
            new TrackEntity
            {
                TrackKind = TrackKinds.Transition,
                VerbId = "SignForward",
                FromActInstanceId = "a1",
                ToActInstanceId = "a1"
            },
            new TrackEntity
            {
                TrackKind = TrackKinds.Transition,
                TransitionType = (byte)TransitionTypeEnum.Forward,
                FromActInstanceId = "a1",
                ToActInstanceId = "a2"
            }
        });

        var list = new List<TrackEntity>(hops);
        Assert.Single(list);
        Assert.Equal("a2", list[0].ToActInstanceId);
    }

    [Fact]
    public void ApplyTraceFromContext_prefers_host_verb_then_command_operation()
    {
        var host = new TrackEntity();
        sailflow.data.TransitionInstanceManager.ApplyTraceFromContext(host, new FlowCommandContext
        {
            CommandOperation = FlowOperation.Run,
            Conditions = new Dictionary<string, string>
            {
                [TrackContextKeys.VerbId] = "Approve"
            }
        });
        Assert.Equal("Approve", host.VerbId);

        var fallback = new TrackEntity();
        sailflow.data.TransitionInstanceManager.ApplyTraceFromContext(fallback, new FlowCommandContext
        {
            CommandOperation = FlowOperation.Transfer
        });
        Assert.Equal("Transfer", fallback.VerbId);
    }
}
