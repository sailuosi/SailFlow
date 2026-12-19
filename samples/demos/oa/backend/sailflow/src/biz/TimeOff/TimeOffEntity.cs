using mooSQL.data;

namespace SleveenAdmin.Sailflow.Biz.TimeOff;

/// <summary>请假业务单（表名/字段自定，语义对齐 deep-office 请假）。</summary>
[SooTable(Name = "oa_timeoff", Caption = "请假申请", Type = DBTableType.Table)]
public class TimeOffEntity
{
    [SooColumn(Name = "toff_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? ToffId { get; set; }

    [SooColumn(Name = "applicant_id", Length = 64)]
    public string ApplicantId { get; set; } = "";

    [SooColumn(Name = "applicant_name", Length = 128)]
    public string ApplicantName { get; set; } = "";

    /// <summary>1 病假 · 2 事假 · 3 婚假</summary>
    [SooColumn(Name = "leave_kind")]
    public int LeaveKind { get; set; }

    [SooColumn(Name = "excuse", Length = 500)]
    public string Excuse { get; set; } = "";

    [SooColumn(Name = "begin_at")]
    public DateTime? BeginAt { get; set; }

    [SooColumn(Name = "finish_at")]
    public DateTime? FinishAt { get; set; }

    [SooColumn(Name = "span_days")]
    public decimal SpanDays { get; set; }

    /// <summary>0 草稿 · 10 审批中 · 20 通过 · 30 驳回 · 40 撤销</summary>
    [SooColumn(Name = "doc_status")]
    public int DocStatus { get; set; } = TimeOffStatus.Draft;

    [SooColumn(Name = "proc_def_id", Tag = "sail.id")]
    public Guid? ProcDefId { get; set; }

    [SooColumn(Name = "proc_ver", Length = 32)]
    public string ProcVer { get; set; } = "1";

    [SooColumn(Name = "proc_inst_id", Tag = "sail.id")]
    public Guid? ProcInstId { get; set; }

    [SooColumn(Name = "flow_no", Length = 64, CanBeNull = true, Caption = "流程编号")]
    public string? FlowNo { get; set; }

    [SooColumn(Name = "flow_progress", Length = 200, CanBeNull = true, Caption = "流程进度")]
    public string? FlowProgress { get; set; }

    [SooColumn(Name = "flow_biz_state", CanBeNull = true, Caption = "流程业务状态(节点bizState)")]
    public int? FlowBizState { get; set; }

    [SooColumn(Name = "flow_started", CanBeNull = true, Caption = "是否已启动流程")]
    public int? FlowStarted { get; set; }

    [SooColumn(Name = "applied_at")]
    public DateTime? AppliedAt { get; set; }
}

public static class TimeOffStatus
{
    public const int Draft = 0;
    public const int Running = 10;
    public const int Approved = 20;
    public const int Rejected = 30;
    public const int Aborted = 40;

    public const string FormCode = "TimeOff";
    public const string BusinessType = "timeoff";
    public const string CreatePath = "/oa/timeoff/create";
    public const string DetailPath = "/oa/timeoff/detail";
    public const string ListPath = "/oa/timeoff";
}
