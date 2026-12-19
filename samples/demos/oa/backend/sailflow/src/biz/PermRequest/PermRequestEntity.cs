using mooSQL.data;

namespace SleveenAdmin.Sailflow.Biz.PermRequest;

[SooTable(Name = "Oa_PermRequest", Caption = "授权申请", Type = DBTableType.Table)]
public class PermRequestEntity
{
    [SooColumn(Name = "Pr_Id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id", Caption = "主键")]
    public Guid? Id { get; set; }

    [SooColumn(Name = "Pr_ApplicantId", Length = 64, Caption = "申请人Id")]
    public string ApplicantId { get; set; } = "";

    [SooColumn(Name = "Pr_ApplicantName", Length = 128, Caption = "申请人名")]
    public string ApplicantName { get; set; } = "";

    [SooColumn(Name = "Pr_InitiatorId", Length = 64, Caption = "发起人Id")]
    public string InitiatorId { get; set; } = "";

    /// <summary>Duty / PostType / Permission</summary>
    [SooColumn(Name = "Pr_TargetKind", Length = 32, Caption = "目标类型")]
    public string TargetKind { get; set; } = "Duty";

    [SooColumn(Name = "Pr_TargetCode", Length = 128, CanBeNull = true, Caption = "目标编码")]
    public string? TargetCode { get; set; }

    [SooColumn(Name = "Pr_TargetId", CanBeNull = true, Caption = "目标Id")]
    public Guid? TargetId { get; set; }

    [SooColumn(Name = "Pr_Reason", Length = 500, Caption = "原因")]
    public string Reason { get; set; } = "";

    [SooColumn(Name = "Pr_ExpectedExpireAt", CanBeNull = true, Caption = "期望失效")]
    public DateTime? ExpectedExpireAt { get; set; }

    /// <summary>0 草稿 · 10 审批中 · 20 通过 · 30 驳回 · 40 撤回</summary>
    [SooColumn(Name = "Pr_DocStatus", Caption = "单据状态")]
    public int DocStatus { get; set; } = PermRequestStatus.Draft;

    [SooColumn(Name = "Pr_ConstraintRuleCode", Length = 64, CanBeNull = true, Caption = "约束规则码")]
    public string? ConstraintRuleCode { get; set; }

    [SooColumn(Name = "Pr_ProcDefId", Tag = "sail.id", CanBeNull = true, Caption = "流程定义")]
    public Guid? ProcDefId { get; set; }

    [SooColumn(Name = "Pr_ProcVer", Length = 32, CanBeNull = true, Caption = "流程版本")]
    public string? ProcVer { get; set; }

    [SooColumn(Name = "Pr_ProcInstId", Tag = "sail.id", CanBeNull = true, Caption = "流程实例")]
    public Guid? ProcInstId { get; set; }

    [SooColumn(Name = "Pr_FlowNo", Length = 64, CanBeNull = true, Caption = "流程编号")]
    public string? FlowNo { get; set; }

    [SooColumn(Name = "Pr_FlowProgress", Length = 200, CanBeNull = true, Caption = "流程进度")]
    public string? FlowProgress { get; set; }

    [SooColumn(Name = "Pr_FlowBizState", CanBeNull = true, Caption = "流程业务状态(节点bizState)")]
    public int? FlowBizState { get; set; }

    [SooColumn(Name = "Pr_FlowStarted", CanBeNull = true, Caption = "是否已启动流程")]
    public int? FlowStarted { get; set; }

    [SooColumn(Name = "Pr_AppliedAt", Caption = "申请时间")]
    public DateTime? AppliedAt { get; set; }
}

public static class PermRequestStatus
{
    public const int Draft = 0;
    public const int Running = 10;
    public const int Approved = 20;
    public const int Rejected = 30;
    public const int Withdrawn = 40;

    public const string FormCode = "PermRequest";
    public const string BusinessType = "perm-request";
    public const string ListPath = "/system/access/perm-requests";
    public const string CreatePath = "/system/access/perm-requests/create";
    public const string DetailPath = "/system/access/perm-requests/detail";
}
