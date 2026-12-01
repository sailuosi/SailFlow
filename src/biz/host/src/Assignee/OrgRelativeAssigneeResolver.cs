using sailflow.assignee;
using sailflow.assignee.Builtin;
using sailflow.data;
using sailflow.hosting;
using sailflow.run;
using sailflow.utils;
using mooSQL.data;

namespace sailflow.biz.Assignee;

/// <summary>
/// 复杂选人编排：锚点人 × 相对规则 × <see cref="IOrgDutyGraph"/>。
/// Type=<c>OrgRelative</c>。宿主须注入 Graph；未注入 → <c>OrgRelativeGraphMissing</c>。
/// </summary>
public class OrgRelativeAssigneeResolver : IAssigneeResolver, IAssigneeResolverWire
{
    public const string TypeCode = "OrgRelative";

    readonly IOrgDutyGraph? _graph;

    public OrgRelativeAssigneeResolver(IOrgDutyGraph? graph = null)
    {
        _graph = graph;
    }

    public SailClient? Sail { get; set; }

    public virtual string Type => TypeCode;

    public virtual void Wire(AssigneePipeline pipeline)
    {
        if (pipeline.Sail != null)
            Sail = pipeline.Sail;
    }

    public virtual PerformerList Resolve(AssigneeResolveContext ctx)
    {
        var graph = _graph;
        if (graph == null)
        {
            throw new WfAssigneeException(
                AssigneeReasonCodes.OrgRelativeGraphMissing,
                "OrgRelative requires IOrgDutyGraph (host). ReasonCode="
                + AssigneeReasonCodes.OrgRelativeGraphMissing);
        }

        var ruleRaw = ConfigPairParams.GetString(ctx.Config, "rule");
        if (OrgRelativeRules.IsDeprecated(ruleRaw))
        {
            throw new WfAssigneeException(
                AssigneeReasonCodes.OrgRelativeRuleInvalid,
                "OrgRelative deprecated rule '" + ruleRaw
                + "' (use UnitLeader/DeptLeader). ReasonCode="
                + AssigneeReasonCodes.OrgRelativeRuleInvalid);
        }

        var rule = OrgRelativeRules.Normalize(ruleRaw);
        if (rule == null)
        {
            throw new WfAssigneeException(
                AssigneeReasonCodes.OrgRelativeRuleInvalid,
                "OrgRelative unknown or missing rule '" + (ruleRaw ?? "")
                + "'. ReasonCode=" + AssigneeReasonCodes.OrgRelativeRuleInvalid);
        }

        var jobId = ConfigPairParams.GetString(ctx.Config, "jobId")
                    ?? ConfigPairParams.GetString(ctx.Config, "jobCode");
        if (OrgRelativeRules.IsJobRule(rule) && string.IsNullOrWhiteSpace(jobId))
        {
            throw new WfAssigneeException(
                AssigneeReasonCodes.OrgRelativeJobIdMissing,
                "OrgRelative rule=" + rule + " requires jobId/jobCode. ReasonCode="
                + AssigneeReasonCodes.OrgRelativeJobIdMissing);
        }

        var anchor = ResolveAnchor(ctx);
        var up = ConfigPairParams.GetInt(ctx.Config, "up") ?? 1;
        var hit = OrgRelativeCatalog.Apply(graph, anchor, rule, jobId, up);

        var excludeSelf = ConfigPairParams.GetBool(ctx.Config, "excludeSelf", false);
        var users = hit.UserIds.AsEnumerable();
        if (excludeSelf)
            users = users.Where(id => !string.Equals(id, anchor, StringComparison.OrdinalIgnoreCase));

        var groupRole = ConfigPairParams.GetString(ctx.Config, "groupRole", GroupRoles.Member);
        var dualWrite = ConfigPairParams.GetBool(ctx.Config, "dualWriteGroupId", false);

        string? unitId = hit.UnitId;
        string? groupId = null;

        if (OrgRelativeRules.IsDeptFamily(rule))
        {
            // 部门键禁止进 Unit*；仅显式双写 Group
            if (dualWrite && !string.IsNullOrEmpty(hit.DeptId))
                groupId = hit.DeptId;
        }
        else if (OrgRelativeRules.IsUnitFamily(rule))
        {
            if (dualWrite && !string.IsNullOrEmpty(unitId))
                groupId = unitId;
        }
        else if (OrgRelativeRules.IsPositionFamily(rule) || rule == OrgRelativeRules.Self)
        {
            // 岗位系 / 本人：Unit 用主单位（可选）；不写 Group
        }

        return ConditionBag.ToPerformers(
            users,
            groupId: groupId,
            groupRole: groupRole,
            unitId: unitId);
    }

    protected virtual string ResolveAnchor(AssigneeResolveContext ctx)
    {
        var source = ConfigPairParams.GetString(ctx.Config, "source", OrgRelativeRules.SourceStarter)
                     ?? OrgRelativeRules.SourceStarter;

        if (string.Equals(source, OrgRelativeRules.SourceForm, StringComparison.OrdinalIgnoreCase))
        {
            var field = ConfigPairParams.GetString(ctx.Config, "sourceField");
            if (string.IsNullOrWhiteSpace(field))
            {
                throw new WfAssigneeException(
                    AssigneeReasonCodes.OrgRelativeAnchorMissing,
                    "OrgRelative source=Form requires sourceField. ReasonCode="
                    + AssigneeReasonCodes.OrgRelativeAnchorMissing);
            }

            var formUser = ConditionBag.Get(ctx, field.Trim());
            if (string.IsNullOrWhiteSpace(formUser))
            {
                throw new WfAssigneeException(
                    AssigneeReasonCodes.OrgRelativeAnchorMissing,
                    "OrgRelative source=Form field '" + field
                    + "' missing. ReasonCode=" + AssigneeReasonCodes.OrgRelativeAnchorMissing);
            }

            return formUser.Trim();
        }

        if (string.Equals(source, OrgRelativeRules.SourceActor, StringComparison.OrdinalIgnoreCase))
        {
            var actor = ctx.Context?.UserId;
            if (string.IsNullOrWhiteSpace(actor))
            {
                throw new WfAssigneeException(
                    AssigneeReasonCodes.OrgRelativeAnchorMissing,
                    "OrgRelative source=Actor but Runner.UserId empty. ReasonCode="
                    + AssigneeReasonCodes.OrgRelativeAnchorMissing);
            }

            return actor.Trim();
        }

        // Starter（默认）
        var pi = LoadProcessInstance(ctx);
        if (pi != null && !string.IsNullOrWhiteSpace(pi.CreatedUserId))
            return pi.CreatedUserId.Trim();

        // 无 PI 时允许 Conditions/Params 测试注入 starterUserId
        var starterOverride = ConditionBag.Get(ctx, "starterUserId")
                              ?? ConfigPairParams.GetString(ctx.Config, "starterUserId");
        if (!string.IsNullOrWhiteSpace(starterOverride))
            return starterOverride.Trim();

        throw new WfAssigneeException(
            AssigneeReasonCodes.OrgRelativeAnchorMissing,
            "OrgRelative source=Starter but process starter missing. ReasonCode="
            + AssigneeReasonCodes.OrgRelativeAnchorMissing);
    }

    protected virtual ProcessInstanceEntity? LoadProcessInstance(AssigneeResolveContext ctx)
    {
        var sail = Sail;
        var piId = ctx.Request.ProcessInstanceId;
        if (sail == null || string.IsNullOrWhiteSpace(piId))
            return null;
        var kit = ctx.Request?.Kit;
        return (kit?.useSQL() ?? sail.UseRunSQL()).findRowById<ProcessInstanceEntity>(piId);
    }
}
