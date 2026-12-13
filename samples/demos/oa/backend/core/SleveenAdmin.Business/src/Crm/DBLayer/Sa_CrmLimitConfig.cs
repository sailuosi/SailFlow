using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmLimitConfig", Caption = "客户限额配置", Type = DBTableType.Table)]
public class Sa_CrmLimitConfig
{
    [SooColumn("Sa_CrmLimitConfigOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmLimitConfigOID { get; set; }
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
    [SooColumn("Type", CanBeNull = true)]
    public int? Type { get; set; }
    [SooColumn("UserIds", Length = 1000, CanBeNull = true)]
    public string? UserIds { get; set; }
    [SooColumn("DeptIds", Length = 1000, CanBeNull = true)]
    public string? DeptIds { get; set; }
    [SooColumn("MaxCount", CanBeNull = true)]
    public int? MaxCount { get; set; }
    [SooColumn("DealCountEnabled", CanBeNull = true)]
    public int? DealCountEnabled { get; set; }
}
