using sailflow.assignee;
using sailflow.assignee.Builtin;
using sailflow.data;
using sailflow.utils;
using sailflow.xml;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>会签债收口：AnyVeto、Captain 例外、Leave 不读 CompleteOrder、串行须 SignTogether。</summary>
public class CountersignLeaveCloseTests
{
    static ActivityInstanceEntity MainAi(short merge = 0) => new()
    {
        ActivityInstanceId = "main",
        LeaveJudgeType = "Collaborate",
        MergeType = merge == 0 ? (short)MergeTypeEnum.Parallel : merge,
        CompareType = (short)CompareTypeEnum.Count,
        CompleteOrder = 1
    };

    [Fact]
    public void Collaborate_AnyRefuse_Is_AnyVeto()
    {
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", Weight = 1m, Agreed = false, Refused = true },
            new() { SignId = "b", Weight = 1m }
        };
        var result = MiPassRateHelper.Evaluate(MainAi(), Array.Empty<ActivityInstanceEntity>(), seats);
        Assert.Equal(LeaveDecisions.NotPassed, result.Decision);
        Assert.Equal("AnyVeto", result.ReasonCode);
    }

    [Fact]
    public void Collaborate_NoRefuse_UnderThreshold_Is_Waiting()
    {
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", Weight = 1m, Agreed = true },
            new() { SignId = "b", Weight = 1m }
        };
        var result = new CollaborateLeaveJudge().CanLeave(new LeaveJudgeContext
        {
            Config = ConfigPair.Create("Collaborate"),
            Request = new LeaveInvokeRequest
            {
                MainActivityInstance = MainAi(),
                ChildActivityInstances = Array.Empty<ActivityInstanceEntity>(),
                Seats = seats
            }
        });
        Assert.Equal(LeaveDecisions.Waiting, result.Decision);
    }

    [Fact]
    public void Collaborate_CompleteOrder_On_Main_Is_Ignored()
    {
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", Weight = 1m, Agreed = true },
            new() { SignId = "b", Weight = 1m }
        };
        var result = MiPassRateHelper.Evaluate(MainAi(), Array.Empty<ActivityInstanceEntity>(), seats);
        Assert.Equal(LeaveDecisions.Waiting, result.Decision);
        Assert.NotEqual(LeaveDecisions.Passed, result.Decision);
    }

    [Fact]
    public void Collaborate_Params_Count_Reached_Is_Passed()
    {
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", Weight = 1m, Agreed = true },
            new() { SignId = "b", Weight = 1m }
        };
        var result = new CollaborateLeaveJudge().CanLeave(new LeaveJudgeContext
        {
            Config = ConfigPair.Create("Collaborate", new Dictionary<string, object?> { ["completeCount"] = 1f }),
            Request = new LeaveInvokeRequest
            {
                MainActivityInstance = MainAi(),
                ChildActivityInstances = Array.Empty<ActivityInstanceEntity>(),
                Seats = seats
            }
        });
        Assert.Equal(LeaveDecisions.Passed, result.Decision);
    }

    [Fact]
    public void GroupCollaborate_AnyMemberRefuse_Is_AnyVeto()
    {
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", GroupId = "g1", Weight = 1m, Refused = true },
            new() { SignId = "b", GroupId = "g1", Weight = 1m, Agreed = true }
        };
        var result = new GroupCollaborateLeaveJudge().CanLeave(new LeaveJudgeContext
        {
            Config = ConfigPair.Create("GroupCollaborate"),
            Request = new LeaveInvokeRequest { Seats = seats }
        });
        Assert.Equal(LeaveDecisions.NotPassed, result.Decision);
        Assert.Equal("AnyVeto", result.ReasonCode);
    }

    [Fact]
    public void Captain_MemberRefuse_Still_Waiting()
    {
        var children = new List<ActivityInstanceEntity>
        {
            new()
            {
                ApprovalStatus = (short)ApprovalStatusEnum.Refused,
                GroupRole = GroupRoles.Member
            },
            new()
            {
                ApprovalStatus = (short)ApprovalStatusEnum.Null,
                GroupRole = GroupRoles.Leader
            }
        };
        var result = new CaptainLeaveJudge().CanLeave(new LeaveJudgeContext
        {
            Config = ConfigPair.Create("Captain"),
            Request = new LeaveInvokeRequest { ChildActivityInstances = children }
        });
        Assert.Equal(LeaveDecisions.Waiting, result.Decision);
    }

    [Fact]
    public void Captain_AllGatesRefuse_Is_NotPassed()
    {
        var children = new List<ActivityInstanceEntity>
        {
            new()
            {
                ApprovalStatus = (short)ApprovalStatusEnum.Agreed,
                GroupRole = GroupRoles.Member
            },
            new()
            {
                ApprovalStatus = (short)ApprovalStatusEnum.Refused,
                GroupRole = GroupRoles.Leader
            }
        };
        var result = new CaptainLeaveJudge().CanLeave(new LeaveJudgeContext
        {
            Config = ConfigPair.Create("Captain"),
            Request = new LeaveInvokeRequest { ChildActivityInstances = children }
        });
        Assert.Equal(LeaveDecisions.NotPassed, result.Decision);
    }

    [Fact]
    public void Race_OneAgree_Still_Passed()
    {
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", Weight = 1m, Agreed = true },
            new() { SignId = "b", Weight = 1m, Refused = true }
        };
        var result = MiPassRateHelper.EvaluateRace(seats);
        Assert.Equal(LeaveDecisions.Passed, result.Decision);
    }

    [Fact]
    public void Sequence_Countersign_Without_SignTogether_Is_Error()
    {
        var issues = ProcessValidator.ValidateUserTaskAssigneeConfig(new List<Activity>
        {
            new()
            {
                ActivityId = "t1",
                ActivityName = "会签",
                ActivityType = ActivityTypeEnum.TaskNode,
                AssigneeSelectModel = "Pick",
                LeaveJudgeType = "Collaborate",
                MultiSignDetail = new MultiSignDetail { MergeType = MergeTypeEnum.Sequence }
            }
        });
        Assert.Contains(issues, i => i.Contains("SignTogether", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void GetMi_NotPassed_Must_Not_Be_True()
    {
        var leave = LeaveJudgeResult.NotPassed("AnyVeto", "veto");
        var asMiTrue = string.Equals(leave.Decision, LeaveDecisions.Passed, StringComparison.OrdinalIgnoreCase);
        Assert.False(asMiTrue);
    }
}
