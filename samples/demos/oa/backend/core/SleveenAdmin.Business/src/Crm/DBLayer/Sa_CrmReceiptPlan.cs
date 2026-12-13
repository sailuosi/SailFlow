using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmReceiptPlan", Caption = "回款计划", Type = DBTableType.Table)]
public class Sa_CrmReceiptPlan
{
    [SooColumn("Sa_CrmReceiptPlanOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmReceiptPlanOID { get; set; }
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
    [SooColumn("DealOID", CanBeNull = true)]
    public Guid? DealOID { get; set; }
    [SooColumn("DealName", Length = 200, CanBeNull = true)]
    public string? DealName { get; set; }
    [SooColumn("AccountOID", CanBeNull = true)]
    public Guid? AccountOID { get; set; }
    [SooColumn("AccountName", Length = 200, CanBeNull = true)]
    public string? AccountName { get; set; }
    [SooColumn("PeriodNo", CanBeNull = true)]
    public int? PeriodNo { get; set; }
    [SooColumn("PlanAmount", CanBeNull = true)]
    public decimal? PlanAmount { get; set; }
    [SooColumn("PlanDate", CanBeNull = true)]
    public DateTime? PlanDate { get; set; }
    [SooColumn("ReturnType", CanBeNull = true)]
    public int? ReturnType { get; set; }
    [SooColumn("ReceiptOID", CanBeNull = true)]
    public Guid? ReceiptOID { get; set; }
    [SooColumn("RemindDays", CanBeNull = true)]
    public int? RemindDays { get; set; }
    [SooColumn("RemindTime", CanBeNull = true)]
    public DateTime? RemindTime { get; set; }
    [SooColumn("OwnerId", Length = 64, CanBeNull = true)]
    public string? OwnerId { get; set; }
    [SooColumn("OwnerName", Length = 128, CanBeNull = true)]
    public string? OwnerName { get; set; }
    [SooColumn("Remark", Length = 500, CanBeNull = true)]
    public string? Remark { get; set; }
}
