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
    [SooColumn("Source", Length = 64, CanBeNull = true)]
    public string? Source { get; set; }
    [SooColumn("OwnerId", Length = 64, CanBeNull = true)]
    public string? OwnerId { get; set; }
    [SooColumn("OwnerName", Length = 128, CanBeNull = true)]
    public string? OwnerName { get; set; }
    [SooColumn("Remark", Length = 500, CanBeNull = true)]
    public string? Remark { get; set; }
    [SooColumn("Converted", CanBeNull = true)]
    public int? Converted { get; set; }
    [SooColumn("AccountOID", CanBeNull = true)]
    public Guid? AccountOID { get; set; }
}
