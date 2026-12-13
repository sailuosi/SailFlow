using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmOppStage", Caption = "商机阶段", Type = DBTableType.Table)]
public class Sa_CrmOppStage
{
    [SooColumn("Sa_CrmOppStageOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmOppStageOID { get; set; }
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
    [SooColumn("StatusTypeOID", CanBeNull = true)]
    public Guid? StatusTypeOID { get; set; }
    [SooColumn("StageName", Length = 64, CanBeNull = true)]
    public string? StageName { get; set; }
    [SooColumn("SortNo", CanBeNull = true)]
    public int? SortNo { get; set; }
    [SooColumn("WinPct", CanBeNull = true)]
    public int? WinPct { get; set; }
}
