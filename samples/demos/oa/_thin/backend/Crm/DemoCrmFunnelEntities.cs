using mooSQL.data;

namespace sailflow.demo.oa.Crm;

[SooTable(Name = "demo_crm_lead", Caption = "线索", Type = DBTableType.Table)]
public class DemoCrmLeadEntity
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

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

[SooTable(Name = "demo_crm_account", Caption = "客户", Type = DBTableType.Table)]
public class DemoCrmAccountEntity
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

    [SooColumn(Name = "remark", Length = 500)]
    public string Remark { get; set; } = "";

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}

[SooTable(Name = "demo_crm_contact", Caption = "联系人", Type = DBTableType.Table)]
public class DemoCrmContactEntity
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

[SooTable(Name = "demo_crm_opp", Caption = "商机", Type = DBTableType.Table)]
public class DemoCrmOppEntity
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

    [SooColumn(Name = "stage_name", Length = 64)]
    public string StageName { get; set; } = "初步接洽";

    [SooColumn(Name = "owner_id", Length = 64)]
    public string OwnerId { get; set; } = "";

    [SooColumn(Name = "owner_name", Length = 128)]
    public string OwnerName { get; set; } = "";

    [SooColumn(Name = "created_at")]
    public DateTime? CreatedAt { get; set; }
}
