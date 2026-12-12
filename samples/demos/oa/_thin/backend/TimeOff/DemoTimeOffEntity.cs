using mooSQL.data;

namespace sailflow.demo.oa.TimeOff;

/// <summary>请假业务单（表名/字段自定，语义对齐 deep-office 请假）。</summary>
[SooTable(Name = "demo_timeoff", Caption = "请假申请", Type = DBTableType.Table)]
public class DemoTimeOffEntity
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

    /// <summary>10 审批中 · 20 通过 · 30 驳回 · 40 撤销</summary>
    [SooColumn(Name = "doc_status")]
    public int DocStatus { get; set; } = DemoTimeOffStatus.Running;

    [SooColumn(Name = "proc_def_id", Tag = "sail.id")]
    public Guid? ProcDefId { get; set; }

    [SooColumn(Name = "proc_ver", Length = 32)]
    public string ProcVer { get; set; } = "1";

    [SooColumn(Name = "proc_inst_id", Tag = "sail.id")]
    public Guid? ProcInstId { get; set; }

    [SooColumn(Name = "applied_at")]
    public DateTime? AppliedAt { get; set; }
}

public static class DemoTimeOffStatus
{
    public const int Running = 10;
    public const int Approved = 20;
    public const int Rejected = 30;
    public const int Aborted = 40;

    public const string FormCode = "DemoTimeOff";
    public const string BusinessType = "timeoff";
    public const string CreatePath = "/oa/timeoff/create";
    public const string DetailPath = "/oa/timeoff/detail";
    public const string ListPath = "/oa/timeoff";
}
