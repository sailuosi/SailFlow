using mooSQL.data;

namespace SleveenAdmin.System.Access.Constraint;

[SooTable(Name = "Oa_ConstraintRule", Caption = "约束规则", Type = DBTableType.Table)]
public class OaConstraintRuleEntity
{
    [SooColumn(Name = "Cr_Id", IsPrimaryKey = true, Caption = "主键")]
    public Guid Id { get; set; }

    [SooColumn(Name = "Cr_Code", Length = 64, CanBeNull = false, Caption = "规则编码")]
    public string Code { get; set; } = "";

    [SooColumn(Name = "Cr_Name", Length = 128, CanBeNull = true, Caption = "显示名")]
    public string? Name { get; set; }

    /// <summary>Ssd / Cardinality / MutualExclusion / Dsd / Condition</summary>
    [SooColumn(Name = "Cr_RuleType", Length = 32, CanBeNull = false, Caption = "规则类型")]
    public string RuleType { get; set; } = OaConstraintRuleTypes.Ssd;

    /// <summary>Deny / RequireApproval / Warning / Log</summary>
    [SooColumn(Name = "Cr_ViolationMode", Length = 32, CanBeNull = false, Caption = "违规处理")]
    public string ViolationMode { get; set; } = OaConstraintViolationModes.Deny;

    [SooColumn(Name = "Cr_Priority", Caption = "优先级(越大越先)")]
    public int Priority { get; set; }

    [SooColumn(Name = "Cr_Status", Length = 16, CanBeNull = false, Caption = "状态")]
    public string Status { get; set; } = "Active";

    [SooColumn(Name = "Cr_MaxCount", Caption = "同组上限")]
    public int MaxCount { get; set; } = 1;

    [SooColumn(Name = "Cr_Remark", Length = 256, CanBeNull = true, Caption = "备注")]
    public string? Remark { get; set; }

    [SooColumn(Name = "Cr_CreateTime", Caption = "创建时间")]
    public DateTime CreateTime { get; set; }

    [SooColumn(Name = "Cr_UpdateTime", CanBeNull = true, Caption = "更新时间")]
    public DateTime? UpdateTime { get; set; }
}

[SooTable(Name = "Oa_ConstraintRuleItem", Caption = "约束规则项", Type = DBTableType.Table)]
public class OaConstraintRuleItemEntity
{
    [SooColumn(Name = "Ci_Id", IsPrimaryKey = true, Caption = "主键")]
    public Guid Id { get; set; }

    [SooColumn(Name = "Ci_RuleId", Caption = "规则Id")]
    public Guid RuleId { get; set; }

    [SooColumn(Name = "Ci_GroupNo", Caption = "组号")]
    public int GroupNo { get; set; }

    /// <summary>Duty / PostType / Permission / User</summary>
    [SooColumn(Name = "Ci_TargetKind", Length = 32, CanBeNull = false, Caption = "目标类型")]
    public string TargetKind { get; set; } = "Duty";

    [SooColumn(Name = "Ci_TargetId", CanBeNull = true, Caption = "目标Id")]
    public Guid? TargetId { get; set; }

    [SooColumn(Name = "Ci_TargetCode", Length = 128, CanBeNull = true, Caption = "目标编码")]
    public string? TargetCode { get; set; }
}

public static class OaConstraintRuleTypes
{
    public const string Ssd = "Ssd";
    public const string Cardinality = "Cardinality";
    public const string MutualExclusion = "MutualExclusion";
    public const string Dsd = "Dsd";
    public const string Condition = "Condition";
}

public static class OaConstraintViolationModes
{
    public const string Deny = "Deny";
    public const string RequireApproval = "RequireApproval";
    public const string Warning = "Warning";
    public const string Log = "Log";
}

public sealed class OaConstraintCheckRequest
{
    public Guid? UserId { get; set; }
    /// <summary>本次拟新增的目标（Duty/PostType Id 或 Code）。</summary>
    public string TargetKind { get; set; } = "Duty";
    public Guid? TargetId { get; set; }
    public string? TargetCode { get; set; }
    /// <summary>变更后该用户将持有的目标 Id 集合（含新增）。</summary>
    public List<string> HeldTargets { get; set; } = [];
    /// <summary>基数：当前成员数（含本次）。</summary>
    public int? MemberCountAfter { get; set; }
}

public sealed class OaConstraintCheckResult
{
    public bool Allowed { get; set; } = true;
    public string? Mode { get; set; }
    public string? RuleCode { get; set; }
    public string? Message { get; set; }
    public bool RequireApproval => Mode == OaConstraintViolationModes.RequireApproval;
}
