using mooSQL.data;

namespace sailflow.demo.oa.Crm;

[SooTable(Name = "demo_crm_deal", Caption = "合同", Type = DBTableType.Table)]
public class DemoCrmDealEntity
{
    [SooColumn(Name = "deal_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? DealId { get; set; }

    [SooColumn(Name = "deal_no", Length = 64)]
    public string DealNo { get; set; } = "";

    [SooColumn(Name = "deal_name", Length = 200)]
    public string DealName { get; set; } = "";

    [SooColumn(Name = "account_id", Tag = "sail.id")]
    public Guid? AccountId { get; set; }

    [SooColumn(Name = "account_name", Length = 200)]
    public string AccountName { get; set; } = "";

    [SooColumn(Name = "owner_id", Length = 64)]
    public string OwnerId { get; set; } = "";

    [SooColumn(Name = "owner_name", Length = 128)]
    public string OwnerName { get; set; } = "";

    [SooColumn(Name = "amount")]
    public decimal Amount { get; set; }

    [SooColumn(Name = "discount_pct")]
    public decimal DiscountPct { get; set; }

    [SooColumn(Name = "sign_party_a", Length = 128)]
    public string SignPartyA { get; set; } = "";

    [SooColumn(Name = "sign_party_b", Length = 128)]
    public string SignPartyB { get; set; } = "";

    [SooColumn(Name = "remark", Length = 500)]
    public string Remark { get; set; } = "";

    [SooColumn(Name = "doc_status")]
    public int DocStatus { get; set; } = DemoDocStatus.Draft;

    [SooColumn(Name = "proc_def_id", Tag = "sail.id")]
    public Guid? ProcDefId { get; set; }

    [SooColumn(Name = "proc_ver", Length = 32)]
    public string ProcVer { get; set; } = "1";

    [SooColumn(Name = "proc_inst_id", Tag = "sail.id")]
    public Guid? ProcInstId { get; set; }

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }

    [SooColumn(Name = "updated_at")]
    public DateTime? UpdatedAt { get; set; }
}

public static class DemoCrmDealCodes
{
    public const string FormCode = "DemoCrmDeal";
    public const string BusinessType = "crm_deal";
}
