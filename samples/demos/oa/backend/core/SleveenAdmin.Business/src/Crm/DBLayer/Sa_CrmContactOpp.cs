using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmContactOpp", Caption = "联系人商机关联", Type = DBTableType.Table)]
public class Sa_CrmContactOpp
{
    [SooColumn("Sa_CrmContactOppOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmContactOppOID { get; set; }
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
    [SooColumn("ContactOID", CanBeNull = true)]
    public Guid? ContactOID { get; set; }
    [SooColumn("OppOID", CanBeNull = true)]
    public Guid? OppOID { get; set; }
}
