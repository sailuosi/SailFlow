using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmLead", Caption = "线索", Type = DBTableType.Table)]
public class Sa_CrmLead
{
    [SooColumn("Sa_CrmLeadOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmLeadOID { get; set; }
    [SooColumn("SYS_Created", CanBeNull = true)]
    public DateTime? SYS_Created { get; set; }
    [SooColumn("SYS_LAST_UPD", CanBeNull = true)]
    public DateTime? SYS_LAST_UPD { get; set; }
    [SooColumn("SYS_Deleted", CanBeNull = true)]
    public int? SYS_Deleted { get; set; }
    [SooColumn("SYS_CreatedBy", CanBeNull = true)]
    public Guid? SYS_CreatedBy { get; set; }
    [SooColumn("SYS_ORG", CanBeNull = true)]
    public Guid? SYS_ORG { get; set; }
    [SooColumn("SYS_LAST_UPD_BY", CanBeNull = true)]
    public Guid? SYS_LAST_UPD_BY { get; set; }
    [SooColumn("LeadName", Length = 200, CanBeNull = true)]
    public string? LeadName { get; set; }
    [SooColumn("Mobile", Length = 32, CanBeNull = true)]
    public string? Mobile { get; set; }
    [SooColumn("Telephone", Length = 32, CanBeNull = true)]
    public string? Telephone { get; set; }
    [SooColumn("QQ", Length = 32, CanBeNull = true)]
    public string? QQ { get; set; }
    [SooColumn("Wechat", Length = 64, CanBeNull = true)]
    public string? Wechat { get; set; }
    [SooColumn("Email", Length = 128, CanBeNull = true)]
    public string? Email { get; set; }
    [SooColumn("AreaId", CanBeNull = true)]
    public int? AreaId { get; set; }
    [SooColumn("DetailAddress", Length = 500, CanBeNull = true)]
    public string? DetailAddress { get; set; }
    [SooColumn("IndustryId", CanBeNull = true)]
    public int? IndustryId { get; set; }
    [SooColumn("Level", CanBeNull = true)]
    public int? Level { get; set; }
    [SooColumn("Source", Length = 64, CanBeNull = true)]
    public string? Source { get; set; }
    [SooColumn("SourceId", CanBeNull = true)]
    public int? SourceId { get; set; }
    [SooColumn("OwnerId", Length = 64, CanBeNull = true)]
    public string? OwnerId { get; set; }
    [SooColumn("OwnerName", Length = 128, CanBeNull = true)]
    public string? OwnerName { get; set; }
    [SooColumn("FollowUpStatus", CanBeNull = true)]
    public int? FollowUpStatus { get; set; }
    [SooColumn("ContactLastTime", CanBeNull = true)]
    public DateTime? ContactLastTime { get; set; }
    [SooColumn("ContactLastContent", Length = 500, CanBeNull = true)]
    public string? ContactLastContent { get; set; }
    [SooColumn("ContactNextTime", CanBeNull = true)]
    public DateTime? ContactNextTime { get; set; }
    [SooColumn("Converted", CanBeNull = true)]
    public int? Converted { get; set; }
    [SooColumn("AccountOID", CanBeNull = true)]
    public Guid? AccountOID { get; set; }
    [SooColumn("Remark", Length = 500, CanBeNull = true)]
    public string? Remark { get; set; }
}
