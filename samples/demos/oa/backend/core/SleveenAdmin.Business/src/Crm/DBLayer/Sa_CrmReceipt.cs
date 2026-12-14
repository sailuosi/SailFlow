using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmReceipt", Caption = "回款", Type = DBTableType.Table)]
public class Sa_CrmReceipt
{
    [SooColumn("Sa_CrmReceiptOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmReceiptOID { get; set; }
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
    [SooColumn("ReceiptNo", Length = 64, CanBeNull = true)]
    public string? ReceiptNo { get; set; }
    [SooColumn("DealOID", CanBeNull = true)]
    public Guid? DealOID { get; set; }
    [SooColumn("DealName", Length = 200, CanBeNull = true)]
    public string? DealName { get; set; }
    [SooColumn("PlanOID", CanBeNull = true)]
    public Guid? PlanOID { get; set; }
    [SooColumn("AccountOID", CanBeNull = true)]
    public Guid? AccountOID { get; set; }
    [SooColumn("AccountName", Length = 200, CanBeNull = true)]
    public string? AccountName { get; set; }
    [SooColumn("OwnerId", Length = 64, CanBeNull = true)]
    public string? OwnerId { get; set; }
    [SooColumn("OwnerName", Length = 128, CanBeNull = true)]
    public string? OwnerName { get; set; }
    [SooColumn("Amount", CanBeNull = true)]
    public decimal? Amount { get; set; }
    [SooColumn("PayWay", CanBeNull = true)]
    public int? PayWay { get; set; }
    [SooColumn("ReturnType", CanBeNull = true)]
    public int? ReturnType { get; set; }
    [SooColumn("ReceivedAt", CanBeNull = true)]
    public DateTime? ReceivedAt { get; set; }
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
