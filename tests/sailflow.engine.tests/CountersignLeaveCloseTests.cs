using sailflow.assignee;
using sailflow.assignee.Builtin;
using sailflow.data;
using sailflow.run;
using sailflow.utils;
using sailflow.xml;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>会签债收口：vetoPolicy Any/Threshold/Soft、弃权、Captain 例外、Leave 不读 CompleteOrder。</summary>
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

    static LeaveJudgeResult Collaborate(IList<LeaveSeatSnapshot> seats, Dictionary<string, object?>? parms = null)
        => new CollaborateLeaveJudge().CanLeave(new LeaveJudgeContext
        {
            Config = ConfigPair.Create("Collaborate", parms),
            Request = new LeaveInvokeRequest
            {
                MainActivityInstance = MainAi(),
                ChildActivityInstances = Array.Empty<ActivityInstanceEntity>(),
                Seats = seats
            }
        });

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
        var result = Collaborate(seats);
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
        var result = Collaborate(seats, new Dictionary<string, object?> { ["completeCount"] = 1f });
        Assert.Equal(LeaveDecisions.Passed, result.Decision);
    }

    [Fact]
    public void Collaborate_Threshold_OneRefuse_UnderAllowance_Is_Waiting()
    {
        // C2: 3 席 completeCount=2 Threshold；1 拒 1 同 → Waiting（反对未超补集）
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", Weight = 1m, Agreed = true },
            new() { SignId = "b", Weight = 1m, Refused = true },
            new() { SignId = "c", Weight = 1m }
        };
        var result = Collaborate(seats, new Dictionary<string, object?>
        {
            ["completeCount"] = 2f,
            ["vetoPolicy"] = "Threshold"
        });
        Assert.Equal(LeaveDecisions.Waiting, result.Decision);
    }

    [Fact]
    public void Collaborate_Threshold_RefuseExceedsAllowance_Is_CountRefused()
    {
        // C3: 3 席 completeCount=2；2 拒 → NotPassed CountRefused
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", Weight = 1m, Refused = true },
            new() { SignId = "b", Weight = 1m, Refused = true },
            new() { SignId = "c", Weight = 1m }
        };
        var result = Collaborate(seats, new Dictionary<string, object?>
        {
            ["completeCount"] = 2f,
            ["vetoPolicy"] = "Threshold"
        });
        Assert.Equal(LeaveDecisions.NotPassed, result.Decision);
        Assert.Equal("CountRefused", result.ReasonCode);
    }

    [Fact]
    public void Collaborate_Soft_Refuse_Still_Waiting_Until_Settled()
    {
        // C4: Soft 下反对不否决；有 Open → Waiting
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", Weight = 1m, Refused = true },
            new() { SignId = "b", Weight = 1m }
        };
        var result = Collaborate(seats, new Dictionary<string, object?>
        {
            ["completeCount"] = 2f,
            ["vetoPolicy"] = "Soft"
        });
        Assert.Equal(LeaveDecisions.Waiting, result.Decision);
    }

    [Fact]
    public void Collaborate_Soft_AllSettledShort_Is_NotPassed()
    {
        // C5: Soft 全结清未达阈 → AllSettledShort
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", Weight = 1m, Agreed = true },
            new() { SignId = "b", Weight = 1m, Refused = true }
        };
        var result = Collaborate(seats, new Dictionary<string, object?>
        {
            ["completeCount"] = 2f,
            ["vetoPolicy"] = "Soft"
        });
        Assert.Equal(LeaveDecisions.NotPassed, result.Decision);
        Assert.Equal("AllSettledShort", result.ReasonCode);
    }

    [Fact]
    public void Collaborate_Abstain_Does_Not_Block_Agree_Threshold()
    {
        // C13: 弃权不增 A/R；同意达阈可 Passed
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", Weight = 1m, Agreed = true },
            new() { SignId = "b", Weight = 1m, Abstain = true },
            new() { SignId = "c", Weight = 1m }
        };
        var result = Collaborate(seats, new Dictionary<string, object?>
        {
            ["completeCount"] = 1f,
            ["vetoPolicy"] = "Threshold"
        });
        Assert.Equal(LeaveDecisions.Passed, result.Decision);
    }

    [Fact]
    public void Collaborate_Invalid_VetoPolicy_Throws_LeaveConfigInvalid()
    {
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", Weight = 1m, Agreed = true }
        };
        var ex = Assert.Throws<WfAssigneeException>(() => Collaborate(seats, new Dictionary<string, object?>
        {
            ["vetoPolicy"] = "Nope"
        }));
        Assert.Equal(AssigneeReasonCodes.LeaveConfigInvalid, ex.ReasonCode);
    }

    [Fact]
    public void Collaborate_Threshold_AllSettled_Short_Is_NotPassed()
    {
        // 同意未达阈、反对未超补集、无打开席（含弃权）→ AllSettledShort，禁止死等
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", Weight = 1m, Agreed = true },
            new() { SignId = "b", Weight = 1m, Abstain = true },
            new() { SignId = "c", Weight = 1m, Refused = true }
        };
        var result = Collaborate(seats, new Dictionary<string, object?>
        {
            ["completeCount"] = 2f,
            ["vetoPolicy"] = "Threshold"
        });
        Assert.Equal(LeaveDecisions.NotPassed, result.Decision);
        Assert.Equal("AllSettledShort", result.ReasonCode);
    }

    [Fact]
    public void Collaborate_Rate06_Weight06_Is_Passed()
    {
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", Weight = 0.6m, Agreed = true },
            new() { SignId = "b", Weight = 0.25m },
            new() { SignId = "c", Weight = 0.15m }
        };
        var result = Collaborate(seats, new Dictionary<string, object?>
        {
            ["completeRate"] = 0.6,
            ["vetoPolicy"] = "Threshold"
        });
        Assert.Equal(LeaveDecisions.Passed, result.Decision);
    }

    [Fact]
    public void Collaborate_Weighted_SameRoot_Agree_Counted_Once()
    {
        // C9: 同根代理同意各记一次根权
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "root", Weight = 2m, Agreed = true },
            new() { SignId = "proxy", Weight = 1m, ProxySignId = "root", Agreed = true },
            new() { SignId = "other", Weight = 1m }
        };
        var result = Collaborate(seats, new Dictionary<string, object?>
        {
            ["completeCount"] = 2f,
            ["vetoPolicy"] = "Threshold"
        });
        Assert.Equal(LeaveDecisions.Passed, result.Decision);
    }

    [Fact]
    public void GroupCollaborate_AnyMemberRefuse_Fails_Group_Then_Node()
    {
        // 单组：组内 Any 否组 → 组间 And 达不到阈 → NotPassed（Reason 为组间码）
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
    }

    [Fact]
    public void GroupCollaborate_Any_OrJoin_OtherGroup_Still_Passed()
    {
        // 组间 Or：g1 内 Any 否组，g2 全同意 → 节点 Passed
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", GroupId = "g1", Weight = 1m, Refused = true },
            new() { SignId = "b", GroupId = "g1", Weight = 1m },
            new() { SignId = "c", GroupId = "g2", Weight = 1m, Agreed = true },
            new() { SignId = "d", GroupId = "g2", Weight = 1m, Agreed = true }
        };
        var result = new GroupCollaborateLeaveJudge().CanLeave(new LeaveJudgeContext
        {
            Config = ConfigPair.Create("GroupCollaborate", new Dictionary<string, object?>
            {
                ["groupJoin"] = "Or",
                ["completeRate"] = 1f,
                ["vetoPolicy"] = "Any"
            }),
            Request = new LeaveInvokeRequest { Seats = seats }
        });
        Assert.Equal(LeaveDecisions.Passed, result.Decision);
    }

    [Fact]
    public void GroupCollaborate_Threshold_Refuse_UnderAllowance_Group_Still_Pending()
    {
        var seats = new List<LeaveSeatSnapshot>
        {
            new() { SignId = "a", GroupId = "g1", Weight = 1m, Agreed = true },
            new() { SignId = "b", GroupId = "g1", Weight = 1m, Refused = true },
            new() { SignId = "c", GroupId = "g1", Weight = 1m }
        };
        var result = new GroupCollaborateLeaveJudge().CanLeave(new LeaveJudgeContext
        {
            Config = ConfigPair.Create("GroupCollaborate", new Dictionary<string, object?>
            {
                ["completeCount"] = 2f,
                ["vetoPolicy"] = "Threshold"
            }),
            Request = new LeaveInvokeRequest { Seats = seats }
        });
        Assert.Equal(LeaveDecisions.Waiting, result.Decision);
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
