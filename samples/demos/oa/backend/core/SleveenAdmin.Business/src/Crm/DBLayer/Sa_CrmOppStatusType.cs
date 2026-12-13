using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmOppStatusType", Caption = "商机状态组", Type = DBTableType.Table)]
public class Sa_CrmOppStatusType
{
    [SooColumn("Sa_CrmOppStatusTypeOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmOppStatusTypeOID { get; set; }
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
    [SooColumn("TypeName", Length = 128, CanBeNull = true)]
    public string? TypeName { get; set; }
    [SooColumn("DeptIds", Length = 500, CanBeNull = true)]
    public string? DeptIds { get; set; }
}
