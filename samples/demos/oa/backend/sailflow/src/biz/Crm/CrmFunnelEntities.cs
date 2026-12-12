using mooSQL.data;

namespace SleveenAdmin.Sailflow.Biz.Crm;

[SooTable(Name = "crm_lead", Caption = "线索", Type = DBTableType.Table)]
public class CrmLeadEntity
{
    [SooColumn(Name = "lead_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? LeadId { get; set; }

    [SooColumn(Name = "lead_name", Length = 200)]
    public string LeadName { get; set; } = "";

    [SooColumn(Name = "mobile", Length = 32)]
    public string Mobile { get; set; } = "";

    [SooColumn(Name = "source", Length = 64)]
    public string Source { get; set; } = "";

    [SooColumn(Name = "owner_id", Length = 64)]
    public string OwnerId { get; set; } = "";

    [SooColumn(Name = "owner_name", Length = 128)]
    public string OwnerName { get; set; } = "";

    [SooColumn(Name = "remark", Length = 500)]
    public string Remark { get; set; } = "";

    /// <summary>已转化为客户。</summary>
    [SooColumn(Name = "converted")]
    public bool Converted { get; set; }

    [SooColumn(Name = "account_id", Tag = "sail.id")]
    public Guid? AccountId { get; set; }

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

[SooTable(Name = "crm_account", Caption = "客户", Type = DBTableType.Table)]
public class CrmAccountEntity
{
    [SooColumn(Name = "account_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? AccountId { get; set; }

    [SooColumn(Name = "account_name", Length = 200)]
    public string AccountName { get; set; } = "";

    [SooColumn(Name = "industry", Length = 64)]
    public string Industry { get; set; } = "";

    [SooColumn(Name = "owner_id", Length = 64)]
    public string OwnerId { get; set; } = "";

    [SooColumn(Name = "owner_name", Length = 128)]
    public string OwnerName { get; set; } = "";

    /// <summary>true 表示在公海，可被认领。</summary>
    [SooColumn(Name = "in_pool")]
    public bool InPool { get; set; }

    [SooColumn(Name = "remark", Length = 500)]
    public string Remark { get; set; } = "";

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

[SooTable(Name = "crm_contact", Caption = "联系人", Type = DBTableType.Table)]
public class CrmContactEntity
{
    [SooColumn(Name = "contact_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? ContactId { get; set; }

    [SooColumn(Name = "account_id", Tag = "sail.id")]
    public Guid? AccountId { get; set; }

    [SooColumn(Name = "contact_name", Length = 128)]
    public string ContactName { get; set; } = "";

    [SooColumn(Name = "mobile", Length = 32)]
    public string Mobile { get; set; } = "";

    [SooColumn(Name = "title", Length = 64)]
    public string Title { get; set; } = "";

    [SooColumn(Name = "owner_id", Length = 64)]
    public string OwnerId { get; set; } = "";

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

[SooTable(Name = "crm_opp", Caption = "商机", Type = DBTableType.Table)]
public class CrmOppEntity
{
    [SooColumn(Name = "opp_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? OppId { get; set; }

    [SooColumn(Name = "opp_name", Length = 200)]
    public string OppName { get; set; } = "";

    [SooColumn(Name = "account_id", Tag = "sail.id")]
    public Guid? AccountId { get; set; }

    [SooColumn(Name = "account_name", Length = 200)]
    public string AccountName { get; set; } = "";

    [SooColumn(Name = "amount")]
    public decimal Amount { get; set; }

    [SooColumn(Name = "stage_id", Tag = "sail.id")]
    public Guid? StageId { get; set; }

    [SooColumn(Name = "stage_name", Length = 64)]
    public string StageName { get; set; } = "初步接洽";

    [SooColumn(Name = "owner_id", Length = 64)]
    public string OwnerId { get; set; } = "";

    [SooColumn(Name = "owner_name", Length = 128)]
    public string OwnerName { get; set; } = "";

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

[SooTable(Name = "crm_opp_stage", Caption = "商机阶段", Type = DBTableType.Table)]
public class CrmOppStageEntity
{
    [SooColumn(Name = "stage_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? StageId { get; set; }

    [SooColumn(Name = "stage_name", Length = 64)]
    public string StageName { get; set; } = "";

    [SooColumn(Name = "sort_no")]
    public int SortNo { get; set; }

    /// <summary>赢单概率 0–100。</summary>
    [SooColumn(Name = "win_pct")]
    public int WinPct { get; set; }

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

[SooTable(Name = "crm_sku", Caption = "CRM产品", Type = DBTableType.Table)]
public class CrmSkuEntity
{
    [SooColumn(Name = "sku_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? SkuId { get; set; }

    [SooColumn(Name = "sku_code", Length = 64)]
    public string SkuCode { get; set; } = "";

    [SooColumn(Name = "sku_name", Length = 200)]
    public string SkuName { get; set; } = "";

    [SooColumn(Name = "unit", Length = 16)]
    public string Unit { get; set; } = "件";

    [SooColumn(Name = "price")]
    public decimal Price { get; set; }

    /// <summary>1 在售 · 0 停用</summary>
    [SooColumn(Name = "status")]
    public int Status { get; set; } = 1;

    [SooColumn(Name = "remark", Length = 500)]
    public string Remark { get; set; } = "";

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

[SooTable(Name = "crm_follow", Caption = "跟进记录", Type = DBTableType.Table)]
public class CrmFollowEntity
{
    [SooColumn(Name = "follow_id", IsPrimaryKey = true, AutoKey = "SailId", Tag = "sail.id")]
    public Guid? FollowId { get; set; }

    /// <summary>lead · account · contact · opp · deal</summary>
    [SooColumn(Name = "biz_kind", Length = 32)]
    public string BizKind { get; set; } = "";

    [SooColumn(Name = "biz_id", Tag = "sail.id")]
    public Guid? BizId { get; set; }

    [SooColumn(Name = "content", Length = 1000)]
    public string Content { get; set; } = "";

    [SooColumn(Name = "next_at")]
    public DateTime? NextAt { get; set; }

    [SooColumn(Name = "owner_id", Length = 64)]
    public string OwnerId { get; set; } = "";

    [SooColumn(Name = "owner_name", Length = 128)]
    public string OwnerName { get; set; } = "";

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}
