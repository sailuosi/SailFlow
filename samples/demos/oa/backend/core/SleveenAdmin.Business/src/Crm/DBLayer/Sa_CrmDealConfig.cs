using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmDealConfig", Caption = "合同到期配置", Type = DBTableType.Table)]
public class Sa_CrmDealConfig
{
    [SooColumn("Sa_CrmDealConfigOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmDealConfigOID { get; set; }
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
    [SooColumn("NotifyEnabled", CanBeNull = true)]
    public int? NotifyEnabled { get; set; }
    [SooColumn("NotifyDays", CanBeNull = true)]
    public int? NotifyDays { get; set; }
}
