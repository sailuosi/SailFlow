using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmOpp", Caption = "商机", Type = DBTableType.Table)]
public class Sa_CrmOpp
{
    [SooColumn("Sa_CrmOppOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmOppOID { get; set; }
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
    [SooColumn("OppName", Length = 200, CanBeNull = true)]
    public string? OppName { get; set; }
    [SooColumn("AccountOID", CanBeNull = true)]
    public Guid? AccountOID { get; set; }
    [SooColumn("AccountName", Length = 200, CanBeNull = true)]
    public string? AccountName { get; set; }
    [SooColumn("Amount", CanBeNull = true)]
    public decimal? Amount { get; set; }
    [SooColumn("StageOID", CanBeNull = true)]
    public Guid? StageOID { get; set; }
    [SooColumn("StageName", Length = 64, CanBeNull = true)]
    public string? StageName { get; set; }
    [SooColumn("OwnerId", Length = 64, CanBeNull = true)]
    public string? OwnerId { get; set; }
    [SooColumn("OwnerName", Length = 128, CanBeNull = true)]
    public string? OwnerName { get; set; }
}
