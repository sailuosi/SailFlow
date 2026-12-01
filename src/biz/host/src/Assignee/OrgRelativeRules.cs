namespace sailflow.biz.Assignee;

/// <summary>OrgRelative Params.rule 闭集（单位系 / 部门系 / 岗位系 / 本人）。</summary>
public static class OrgRelativeRules
{
    public const string Self = "Self";

    // 单位系
    public const string UnitLeader = "UnitLeader";
    public const string UnitChargeLeader = "UnitChargeLeader";
    public const string ParentUnitLeader = "ParentUnitLeader";
    public const string ParentUnitChargeLeader = "ParentUnitChargeLeader";
    public const string ChildUnitLeaders = "ChildUnitLeaders";
    public const string UnitJob = "UnitJob";
    public const string ParentUnitJob = "ParentUnitJob";

    // 部门系
    public const string DeptLeader = "DeptLeader";
    public const string DeptChargeLeader = "DeptChargeLeader";
    public const string ParentDeptLeader = "ParentDeptLeader";
    public const string ParentDeptChargeLeader = "ParentDeptChargeLeader";
    public const string ChildDeptLeaders = "ChildDeptLeaders";
    public const string DeptJob = "DeptJob";
    public const string ParentDeptJob = "ParentDeptJob";

    // 岗位系
    public const string PositionPeers = "PositionPeers";
    public const string SuperiorPosition = "SuperiorPosition";

    public const string SourceStarter = "Starter";
    public const string SourceActor = "Actor";
    public const string SourceForm = "Form";

    /// <summary>废弃笼统码（发布/运行拒收）。</summary>
    public static readonly string[] DeprecatedCodes = { "OrgLeader", "PrimaryOrg" };

    public static readonly string[] All =
    {
        Self,
        UnitLeader, UnitChargeLeader, ParentUnitLeader, ParentUnitChargeLeader,
        ChildUnitLeaders, UnitJob, ParentUnitJob,
        DeptLeader, DeptChargeLeader, ParentDeptLeader, ParentDeptChargeLeader,
        ChildDeptLeaders, DeptJob, ParentDeptJob,
        PositionPeers, SuperiorPosition
    };

    public static readonly string[] UnitFamily =
    {
        UnitLeader, UnitChargeLeader, ParentUnitLeader, ParentUnitChargeLeader,
        ChildUnitLeaders, UnitJob, ParentUnitJob
    };

    public static readonly string[] DeptFamily =
    {
        DeptLeader, DeptChargeLeader, ParentDeptLeader, ParentDeptChargeLeader,
        ChildDeptLeaders, DeptJob, ParentDeptJob
    };

    public static readonly string[] PositionFamily = { PositionPeers, SuperiorPosition };

    public static readonly string[] JobRules = { UnitJob, ParentUnitJob, DeptJob, ParentDeptJob };

    public static readonly string[] ParentClimbRules =
    {
        ParentUnitLeader, ParentUnitChargeLeader, ParentUnitJob,
        ParentDeptLeader, ParentDeptChargeLeader, ParentDeptJob
    };

    public static bool IsKnown(string? rule) =>
        !string.IsNullOrWhiteSpace(rule)
        && All.Any(r => string.Equals(r, rule.Trim(), StringComparison.OrdinalIgnoreCase));

    public static bool IsDeprecated(string? rule) =>
        !string.IsNullOrWhiteSpace(rule)
        && DeprecatedCodes.Any(c => string.Equals(c, rule.Trim(), StringComparison.OrdinalIgnoreCase));

    public static bool IsJobRule(string? rule) =>
        !string.IsNullOrWhiteSpace(rule)
        && JobRules.Any(r => string.Equals(r, rule.Trim(), StringComparison.OrdinalIgnoreCase));

    public static bool IsUnitFamily(string? rule) =>
        !string.IsNullOrWhiteSpace(rule)
        && UnitFamily.Any(r => string.Equals(r, rule.Trim(), StringComparison.OrdinalIgnoreCase));

    public static bool IsDeptFamily(string? rule) =>
        !string.IsNullOrWhiteSpace(rule)
        && DeptFamily.Any(r => string.Equals(r, rule.Trim(), StringComparison.OrdinalIgnoreCase));

    public static bool IsPositionFamily(string? rule) =>
        !string.IsNullOrWhiteSpace(rule)
        && PositionFamily.Any(r => string.Equals(r, rule.Trim(), StringComparison.OrdinalIgnoreCase));

    public static bool NeedsParentClimb(string? rule) =>
        !string.IsNullOrWhiteSpace(rule)
        && ParentClimbRules.Any(r => string.Equals(r, rule.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string? Normalize(string? rule)
    {
        if (string.IsNullOrWhiteSpace(rule))
            return null;
        var t = rule.Trim();
        return All.FirstOrDefault(r => string.Equals(r, t, StringComparison.OrdinalIgnoreCase));
    }
}
