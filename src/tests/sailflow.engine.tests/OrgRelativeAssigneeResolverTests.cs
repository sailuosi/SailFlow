using sailflow.assignee;
using sailflow.biz.Assignee;
using sailflow.run;
using sailflow.utils;
using sailflow.xml;
using Xunit;

namespace sailflow.engine.tests;

public class OrgRelativeAssigneeResolverTests
{
    static AssigneeResolveContext Ctx(
        string rule,
        string source = "Starter",
        string? sourceField = null,
        string? jobId = null,
        bool excludeSelf = false,
        bool dualWrite = false,
        string? starterUserId = "starter",
        string? actorUserId = "actor",
        IDictionary<string, string>? conditions = null)
    {
        var parms = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["source"] = source,
            ["rule"] = rule,
            ["excludeSelf"] = excludeSelf,
            ["dualWriteGroupId"] = dualWrite
        };
        if (sourceField != null) parms["sourceField"] = sourceField;
        if (jobId != null) parms["jobId"] = jobId;
        if (starterUserId != null) parms["starterUserId"] = starterUserId;

        var cond = conditions != null
            ? new Dictionary<string, string>(conditions, StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        return new AssigneeResolveContext
        {
            Config = ConfigPair.Create(OrgRelativeAssigneeResolver.TypeCode, "Fixed", parms),
            Request = new AssigneeInvokeRequest
            {
                ActivityId = "Act1",
                Context = new FlowCommandContext
                {
                    UserId = actorUserId,
                    Conditions = cond
                }
            }
        };
    }

    static PerformerList Resolve(FakeOrgDutyGraph graph, AssigneeResolveContext ctx)
        => new OrgRelativeAssigneeResolver(graph).Resolve(ctx);

    [Fact]
    public void O1_DeptLeader_calls_DeptLeaders_not_UnitLeaders()
    {
        var g = FakeOrgDutyGraph.Standard();
        g.Calls.Clear();
        var list = Resolve(g, Ctx(OrgRelativeRules.DeptLeader));
        Assert.Single(list);
        Assert.Equal("dl1", list[0].UserId);
        Assert.Contains(nameof(IOrgDutyGraph.DeptLeaders), g.Calls);
        Assert.DoesNotContain(nameof(IOrgDutyGraph.UnitLeaders), g.Calls);
        Assert.NotEqual(g.UserPrimaryUnit["starter"], g.UserPrimaryDept["starter"]);
    }

    [Fact]
    public void O2_unitOnly_DeptLeader_empty_no_UnitLeader_fallback()
    {
        var g = FakeOrgDutyGraph.Standard();
        var list = Resolve(g, Ctx(OrgRelativeRules.DeptLeader, starterUserId: "unitOnly"));
        Assert.Empty(list);
        Assert.DoesNotContain(nameof(IOrgDutyGraph.UnitLeaders), g.Calls);
    }

    [Fact]
    public void O3_UnitCharge_vs_UnitLeader_different_primitives()
    {
        var g = FakeOrgDutyGraph.Standard();
        var leaders = Resolve(g, Ctx(OrgRelativeRules.UnitLeader));
        g.Calls.Clear();
        var charge = Resolve(g, Ctx(OrgRelativeRules.UnitChargeLeader));
        Assert.Equal("ul1", leaders[0].UserId);
        Assert.Equal("uc1", charge[0].UserId);
        Assert.Contains(nameof(IOrgDutyGraph.UnitChargeLeaders), g.Calls);
        Assert.DoesNotContain(nameof(IOrgDutyGraph.UnitLeaders), g.Calls);
    }

    [Fact]
    public void O4_DeptRule_UnitId_is_UnitOfDept_not_deptKey()
    {
        var g = FakeOrgDutyGraph.Standard();
        var list = Resolve(g, Ctx(OrgRelativeRules.DeptLeader));
        Assert.Equal("U1", list[0].UnitId);
        Assert.NotEqual("D1", list[0].UnitId);
    }

    [Fact]
    public void O5_dualWrite_off_GroupId_empty_dept_not_in_UnitId()
    {
        var g = FakeOrgDutyGraph.Standard();
        var off = Resolve(g, Ctx(OrgRelativeRules.DeptLeader, dualWrite: false));
        Assert.True(string.IsNullOrEmpty(off[0].GroupId));
        Assert.NotEqual("D1", off[0].UnitId);

        var on = Resolve(g, Ctx(OrgRelativeRules.DeptLeader, dualWrite: true));
        Assert.Equal("D1", on[0].GroupId);
        Assert.Equal("U1", on[0].UnitId);
    }

    [Fact]
    public void O6_SuperiorPosition_skips_Leaders()
    {
        var g = FakeOrgDutyGraph.Standard();
        g.Calls.Clear();
        var list = Resolve(g, Ctx(OrgRelativeRules.SuperiorPosition));
        Assert.Single(list);
        Assert.Equal("boss1", list[0].UserId);
        Assert.DoesNotContain(nameof(IOrgDutyGraph.UnitLeaders), g.Calls);
        Assert.DoesNotContain(nameof(IOrgDutyGraph.DeptLeaders), g.Calls);
        Assert.Contains(nameof(IOrgDutyGraph.SuperiorPositions), g.Calls);
    }

    [Fact]
    public void O7_Form_missing_field_throws_no_Starter_fallback()
    {
        var g = FakeOrgDutyGraph.Standard();
        var ex = Assert.Throws<WfAssigneeException>(() =>
            Resolve(g, Ctx(OrgRelativeRules.DeptLeader, source: "Form", sourceField: "applicant")));
        Assert.Equal(AssigneeReasonCodes.OrgRelativeAnchorMissing, ex.ReasonCode);
    }

    [Fact]
    public void O8_same_rule_different_sources_only_anchor_changes()
    {
        var g = FakeOrgDutyGraph.Standard();
        g.UserPrimaryDept["actor"] = "D0";
        g.UserPrimaryDept["formUser"] = "D1a";

        var starter = Resolve(g, Ctx(OrgRelativeRules.DeptLeader, source: "Starter"));
        var actor = Resolve(g, Ctx(OrgRelativeRules.DeptLeader, source: "Actor"));
        var form = Resolve(g, Ctx(
            OrgRelativeRules.DeptLeader,
            source: "Form",
            sourceField: "applicant",
            conditions: new Dictionary<string, string> { ["applicant"] = "formUser" }));

        Assert.Equal("dl1", starter[0].UserId);
        Assert.Equal("dl0", actor[0].UserId);
        Assert.Equal("dl1a", form[0].UserId);
    }

    [Fact]
    public void O9_DeptJob_without_jobId_throws()
    {
        var g = FakeOrgDutyGraph.Standard();
        var ex = Assert.Throws<WfAssigneeException>(() =>
            Resolve(g, Ctx(OrgRelativeRules.DeptJob)));
        Assert.Equal(AssigneeReasonCodes.OrgRelativeJobIdMissing, ex.ReasonCode);
    }

    [Fact]
    public void O9b_DeptJob_with_jobId_filters_by_primary_dept()
    {
        var g = FakeOrgDutyGraph.Standard();
        var list = Resolve(g, Ctx(OrgRelativeRules.DeptJob, jobId: "JOB_FINANCE"));
        Assert.Single(list);
        Assert.Equal("fin1", list[0].UserId);
    }

    [Fact]
    public void O10_missing_graph_throws()
    {
        var ex = Assert.Throws<WfAssigneeException>(() =>
            new OrgRelativeAssigneeResolver(null).Resolve(Ctx(OrgRelativeRules.Self)));
        Assert.Equal(AssigneeReasonCodes.OrgRelativeGraphMissing, ex.ReasonCode);
    }

    [Fact]
    public void O11_publish_rejects_OrgLeader_and_missing_jobId()
    {
        var badLeader = new Activity
        {
            ActivityId = "a1",
            ActivityName = "t1",
            ActivityType = ActivityTypeEnum.TaskNode,
            AssigneeSelectModel = "Fixed",
            AssigneeResolveType = "OrgRelative",
            AssigneeResolveParams = """{"source":"Starter","rule":"OrgLeader"}""",
            LeaveJudgeType = "Race"
        };
        var issues = ProcessValidator.ValidateUserTaskAssigneeConfig(new[] { badLeader });
        Assert.Contains(issues, s => s.Contains("OrgLeader", StringComparison.Ordinal));

        var badJob = new Activity
        {
            ActivityId = "a2",
            ActivityName = "t2",
            ActivityType = ActivityTypeEnum.TaskNode,
            AssigneeSelectModel = "Fixed",
            AssigneeResolveType = "OrgRelative",
            AssigneeResolveParams = """{"source":"Starter","rule":"DeptJob"}""",
            LeaveJudgeType = "Race"
        };
        var jobIssues = ProcessValidator.ValidateUserTaskAssigneeConfig(new[] { badJob });
        Assert.Contains(jobIssues, s => s.Contains("jobId", StringComparison.OrdinalIgnoreCase));

        var ok = new Activity
        {
            ActivityId = "a3",
            ActivityName = "t3",
            ActivityType = ActivityTypeEnum.TaskNode,
            AssigneeSelectModel = "Fixed",
            AssigneeResolveType = "OrgRelative",
            AssigneeResolveParams = """{"source":"Starter","rule":"DeptLeader"}""",
            LeaveJudgeType = "Race"
        };
        Assert.Empty(ProcessValidator.ValidateUserTaskAssigneeConfig(new[] { ok }));
    }

    [Fact]
    public void ExcludeSelf_removes_anchor()
    {
        var g = FakeOrgDutyGraph.Standard();
        var with = Resolve(g, Ctx(OrgRelativeRules.PositionPeers, excludeSelf: true));
        Assert.DoesNotContain(with, p => p.UserId == "starter");
        Assert.Contains(with, p => p.UserId == "peer1");
    }
}
