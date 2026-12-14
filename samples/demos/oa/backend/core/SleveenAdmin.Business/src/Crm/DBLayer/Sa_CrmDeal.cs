using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmDeal", Caption = "合同", Type = DBTableType.Table)]
public class Sa_CrmDeal
{
    [SooColumn("Sa_CrmDealOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmDealOID { get; set; }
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
    [SooColumn("DealNo", Length = 64, CanBeNull = true)]
    public string? DealNo { get; set; }
    [SooColumn("DealName", Length = 200, CanBeNull = true)]
    public string? DealName { get; set; }
    [SooColumn("AccountOID", CanBeNull = true)]
    public Guid? AccountOID { get; set; }
    [SooColumn("AccountName", Length = 200, CanBeNull = true)]
    public string? AccountName { get; set; }
    [SooColumn("OppOID", CanBeNull = true)]
    public Guid? OppOID { get; set; }
    [SooColumn("OwnerId", Length = 64, CanBeNull = true)]
    public string? OwnerId { get; set; }
    [SooColumn("OwnerName", Length = 128, CanBeNull = true)]
    public string? OwnerName { get; set; }
    [SooColumn("Amount", CanBeNull = true)]
    public decimal? Amount { get; set; }
    [SooColumn("DiscountPct", CanBeNull = true)]
    public decimal? DiscountPct { get; set; }
    [SooColumn("TotalProductPrice", CanBeNull = true)]
    public decimal? TotalProductPrice { get; set; }
    [SooColumn("TotalPrice", CanBeNull = true)]
    public decimal? TotalPrice { get; set; }
    [SooColumn("OrderDate", CanBeNull = true)]
    public DateTime? OrderDate { get; set; }
    [SooColumn("StartTime", CanBeNull = true)]
    public DateTime? StartTime { get; set; }
    [SooColumn("EndTime", CanBeNull = true)]
    public DateTime? EndTime { get; set; }
    [SooColumn("SignContactOID", CanBeNull = true)]
    public Guid? SignContactOID { get; set; }
    [SooColumn("SignContactName", Length = 128, CanBeNull = true)]
    public string? SignContactName { get; set; }
    [SooColumn("SignUserId", Length = 64, CanBeNull = true)]
    public string? SignUserId { get; set; }
    [SooColumn("SignUserName", Length = 128, CanBeNull = true)]
    public string? SignUserName { get; set; }
    [SooColumn("SignPartyA", Length = 128, CanBeNull = true)]
    public string? SignPartyA { get; set; }
    [SooColumn("SignPartyB", Length = 128, CanBeNull = true)]
    public string? SignPartyB { get; set; }
    [SooColumn("ContactLastTime", CanBeNull = true)]
    public DateTime? ContactLastTime { get; set; }
    [SooColumn("Remark", Length = 500, CanBeNull = true)]
    public string? Remark { get; set; }
    [SooColumn("DocStatus", CanBeNull = true)]
    public int? DocStatus { get; set; }
    [SooColumn("ProcDefId", CanBeNull = true)]
    public Guid? ProcDefId { get; set; }
    [SooColumn("ProcInstId", CanBeNull = true)]
    public Guid? ProcInstId { get; set; }
    [SooColumn("ProcVer", Length = 32, CanBeNull = true)]
    public string? ProcVer { get; set; }
    [SooColumn("FlowNo", Length = 64, CanBeNull = true, Caption = "流程编号")]
    public string? FlowNo { get; set; }
    [SooColumn("FlowProgress", Length = 200, CanBeNull = true, Caption = "流程进度")]
    public string? FlowProgress { get; set; }
    [SooColumn("FlowBizState", CanBeNull = true, Caption = "流程业务状态(节点bizState)")]
    public int? FlowBizState { get; set; }
    [SooColumn("FlowStarted", CanBeNull = true, Caption = "是否已启动流程")]
    public int? FlowStarted { get; set; }
}
