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

    [Fact]
    public void Withdraw_invalidates_send_hop_wall_and_vote_but_keeps_transfer()
    {
        Assert.True(TrackKinds.ShouldInvalidateOnWithdraw(new TrackEntity
        {
            TrackId = "t-fwd",
            TrackKind = TrackKinds.Transition,
            TransitionType = (byte)TransitionTypeEnum.Forward
        }));
        Assert.True(TrackKinds.ShouldInvalidateOnWithdraw(new TrackEntity
        {
            TrackId = "t-wall",
            TrackKind = TrackKinds.Transition,
            TransitionType = (byte)TransitionTypeEnum.Forward,
            GroupKey = "g1"
        }));
        Assert.True(TrackKinds.ShouldInvalidateOnWithdraw(new TrackEntity
        {
            TrackId = "t-vote",
            TrackKind = TrackKinds.Transition,
            VerbId = "Run"
        }));
        Assert.False(TrackKinds.ShouldInvalidateOnWithdraw(new TrackEntity
        {
            TrackId = "t-xfer",
            TrackKind = TrackKinds.Assignee,
            VerbId = "Transfer",
            GroupKey = "g1"
        }));
        Assert.False(TrackKinds.ShouldInvalidateOnWithdraw(new TrackEntity
        {
            TrackId = "t-sign",
            TrackKind = TrackKinds.Transition,
            VerbId = "SignForward"
        }));
        Assert.False(TrackKinds.ShouldInvalidateOnWithdraw(new TrackEntity
        {
            TrackId = "t-revise",
            TrackKind = TrackKinds.Transition,
            VerbId = "Revise"
        }));
    }

    [Fact]
    public void StripRelayHopTrace_clears_task_id_on_gateway_hop()
    {
        var hop = new TrackEntity
        {
            Msg = "同意",
            Attitude = "Yes",
            GroupKey = "g1",
            VerbId = "Run",
            TaskId = "task-1",
            CreatedUserId = "u-apply"
        };
        sailflow.data.TransitionInstanceManager.StripRelayHopTrace(hop, new ActivityInstanceEntity
        {
            ActivityType = (short)ActivityTypeEnum.GatewayNode
        });
        Assert.Null(hop.Msg);
        Assert.Null(hop.Attitude);
        Assert.Null(hop.GroupKey);
        Assert.Null(hop.VerbId);
        Assert.Null(hop.TaskId);
        Assert.Equal("u-apply", hop.CreatedUserId);

        var taskHop = new TrackEntity { TaskId = "task-1", VerbId = "Run" };
        sailflow.data.TransitionInstanceManager.StripRelayHopTrace(taskHop, new ActivityInstanceEntity
        {
            ActivityType = (short)ActivityTypeEnum.TaskNode
        });
        Assert.Equal("task-1", taskHop.TaskId);
        Assert.Equal("Run", taskHop.VerbId);
    }

    [Fact]
    public void Revise_no_edge_row_is_not_a_graph_hop()
    {
        Assert.False(TrackKinds.IsGraphTrack(new TrackEntity
        {
            TrackKind = TrackKinds.Transition,
            VerbId = "Revise",
            FromActInstanceId = "a1",
            ToActInstanceId = "a1"
        }));
    }
}
