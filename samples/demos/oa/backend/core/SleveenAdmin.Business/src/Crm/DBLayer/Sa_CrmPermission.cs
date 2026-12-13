using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmPermission", Caption = "CRM数据权限", Type = DBTableType.Table)]
public class Sa_CrmPermission
{
    [SooColumn("Sa_CrmPermissionOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmPermissionOID { get; set; }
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
    [SooColumn("BizType", CanBeNull = true)]
    public int? BizType { get; set; }
    [SooColumn("BizOID", CanBeNull = true)]
    public Guid? BizOID { get; set; }
    [SooColumn("UserId", Length = 64, CanBeNull = true)]
    public string? UserId { get; set; }
    [SooColumn("UserName", Length = 128, CanBeNull = true)]
    public string? UserName { get; set; }
    [SooColumn("Level", CanBeNull = true)]
    public int? Level { get; set; }
}
