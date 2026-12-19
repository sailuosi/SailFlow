using sailflow.assignee;
using sailflow.run;
using sailflow.utils;
using sailflow.xml;
using Xunit;

namespace sailflow.engine.tests;

public class SeatApprovalResolverTests
{
    [Fact]
    public void Vote_No_Maps_To_Refused()
    {
        var resource = new ActivityResource(
            new FlowCommandContext
            {
                Conditions = new Dictionary<string, string>
                {
                    [TrackContextKeys.OpinionAttitude] = "No"
                }
            },
            null,
            new Dictionary<string, string> { [TrackContextKeys.OpinionAttitude] = "No" });

        var activity = new Activity
        {
            OpinionPolicy = new OpinionPolicyDefinition { AttitudeModel = "Vote" }
        };

        Assert.Equal(ApprovalStatusEnum.Refused, SeatApprovalResolver.Resolve(resource, activity));
    }

    [Fact]
    public void Custom_SeatEffect_Refused_Maps()
    {
        var resource = new ActivityResource(
            new FlowCommandContext(),
            null,
            new Dictionary<string, string> { [TrackContextKeys.OpinionAttitude] = "Disagree" });

        var activity = new Activity
        {
            OpinionPolicy = new OpinionPolicyDefinition
            {
                Attitudes =
                {
                    new OpinionAttitudeDefinition
                    {
                        Code = "Disagree",
                        SeatEffect = "Refused"
                    }
                }
            }
        };

        Assert.Equal(ApprovalStatusEnum.Refused, SeatApprovalResolver.Resolve(resource, activity));
    }

    [Fact]
    public void Custom_Disagree_Without_SeatEffect_Stays_Agreed()
    {
        var resource = new ActivityResource(
            new FlowCommandContext(),
            null,
            new Dictionary<string, string> { [TrackContextKeys.OpinionAttitude] = "Disagree" });

        var activity = new Activity
        {
            OpinionPolicy = new OpinionPolicyDefinition
            {
                Attitudes =
                {
                    new OpinionAttitudeDefinition { Code = "Disagree", Label = "不同意" }
                }
            }
        };

        Assert.Equal(ApprovalStatusEnum.Agreed, SeatApprovalResolver.Resolve(resource, activity));
    }

    [Fact]
    public void NoAttitude_Defaults_Agreed()
    {
        var resource = new ActivityResource(new FlowCommandContext(), null, null);
        Assert.Equal(ApprovalStatusEnum.Agreed, SeatApprovalResolver.Resolve(resource, null));
    }

    [Fact]
    public void Vote_None_Maps_To_Abstain()
    {
        var resource = new ActivityResource(
            new FlowCommandContext(),
            null,
            new Dictionary<string, string> { ["opinionAttitude"] = "None" });
        var activity = new Activity
        {
            OpinionPolicy = new OpinionPolicyDefinition { AttitudeModel = "Vote" }
        };
        Assert.Equal(ApprovalStatusEnum.Abstain, SeatApprovalResolver.Resolve(resource, activity));
    }

    [Fact]
    public void Vote_Missing_Attitude_Throws()
    {
        var resource = new ActivityResource(new FlowCommandContext(), null, null);
        var activity = new Activity
        {
            OpinionPolicy = new OpinionPolicyDefinition { AttitudeModel = "Vote" }
        };
        var ex = Assert.Throws<WfAssigneeException>(() => SeatApprovalResolver.Resolve(resource, activity));
        Assert.Equal(AssigneeReasonCodes.VoteAttitudeRequired, ex.ReasonCode);
    }

    [Fact]
    public void Vote_Unknown_Attitude_Throws()
    {
        var resource = new ActivityResource(
            new FlowCommandContext(),
            null,
            new Dictionary<string, string> { [TrackContextKeys.OpinionAttitude] = "Maybe" });
        var activity = new Activity
        {
            OpinionPolicy = new OpinionPolicyDefinition { AttitudeModel = "Vote" }
        };
        var ex = Assert.Throws<WfAssigneeException>(() => SeatApprovalResolver.Resolve(resource, activity));
        Assert.Equal(AssigneeReasonCodes.VoteAttitudeRequired, ex.ReasonCode);
    }
}
