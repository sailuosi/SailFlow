using mooSQL.data;

namespace SleveenAdmin.Sailflow.Biz.Crm;

[SooTable(Name = "crm_receipt", Caption = "回款", Type = DBTableType.Table)]
public class CrmReceiptEntity
{
    [SooColumn(Name = "receipt_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? ReceiptId { get; set; }

    [SooColumn(Name = "receipt_no", Length = 64)]
    public string ReceiptNo { get; set; } = "";

    [SooColumn(Name = "deal_id", Tag = "sail.id")]
    public Guid? DealId { get; set; }

    [SooColumn(Name = "deal_name", Length = 200)]
    public string DealName { get; set; } = "";

    [SooColumn(Name = "plan_id", Tag = "sail.id")]
    public Guid? PlanId { get; set; }

    [SooColumn(Name = "account_name", Length = 200)]
    public string AccountName { get; set; } = "";

    [SooColumn(Name = "owner_id", Length = 64)]
    public string OwnerId { get; set; } = "";

    [SooColumn(Name = "owner_name", Length = 128)]
    public string OwnerName { get; set; } = "";

    [SooColumn(Name = "amount")]
    public decimal Amount { get; set; }

    /// <summary>1 现金 · 2 转账 · 3 支票 · 4 其它</summary>
    [SooColumn(Name = "pay_way")]
    public int PayWay { get; set; } = 2;

    [SooColumn(Name = "received_at")]
    public DateTime? ReceivedAt { get; set; }

    [SooColumn(Name = "remark", Length = 500)]
    public string Remark { get; set; } = "";

    [SooColumn(Name = "doc_status")]
    public int DocStatus { get; set; } = BizDocStatus.Draft;

    [SooColumn(Name = "proc_def_id", Tag = "sail.id")]
    public Guid? ProcDefId { get; set; }

    [SooColumn(Name = "proc_ver", Length = 32)]
    public string ProcVer { get; set; } = "1";

    [SooColumn(Name = "proc_inst_id", Tag = "sail.id")]
    public Guid? ProcInstId { get; set; }

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

public static class CrmReceiptCodes
{
    public const string FormCode = "CrmReceipt";
    public const string BusinessType = "crm_receipt";
}

[SooTable(Name = "crm_receipt_plan", Caption = "回款计划", Type = DBTableType.Table)]
public class CrmReceiptPlanEntity
{
    [SooColumn(Name = "plan_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? PlanId { get; set; }

    [SooColumn(Name = "deal_id", Tag = "sail.id")]
    public Guid? DealId { get; set; }

    [SooColumn(Name = "period_no")]
    public int PeriodNo { get; set; } = 1;

    [SooColumn(Name = "plan_amount")]
    public decimal PlanAmount { get; set; }

    [SooColumn(Name = "plan_date")]
    public DateTime? PlanDate { get; set; }

    [SooColumn(Name = "owner_id", Length = 64)]
    public string OwnerId { get; set; } = "";

    [SooColumn(Name = "remark", Length = 500)]
    public string Remark { get; set; } = "";

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}
