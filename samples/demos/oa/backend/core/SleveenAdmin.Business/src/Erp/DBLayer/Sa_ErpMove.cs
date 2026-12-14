using mooSQL.data;

namespace SleveenAdmin.Business.Erp.DBLayer;

[SooTable(Name = "Sa_ErpMove", Caption = "调拨", Type = DBTableType.Table)]
public class Sa_ErpMove
{
    [SooColumn("Sa_ErpMoveOID", IsPrimaryKey = true)]
    public Guid Sa_ErpMoveOID { get; set; }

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

    [SooColumn("BillNo", Length = 40, CanBeNull = true)]
    public string? BillNo { get; set; }

    [SooColumn("Title", Length = 200, CanBeNull = true)]
    public string? Title { get; set; }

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

    [SooColumn("PartnerOID", CanBeNull = true)]
    public Guid? PartnerOID { get; set; }

    [SooColumn("PartnerName", Length = 200, CanBeNull = true)]
    public string? PartnerName { get; set; }

    [SooColumn("WarehouseOID", CanBeNull = true)]
    public Guid? WarehouseOID { get; set; }

    [SooColumn("WarehouseName", Length = 128, CanBeNull = true)]
    public string? WarehouseName { get; set; }

    [SooColumn("ToWarehouseOID", CanBeNull = true, Caption = "调入仓库")]
    public Guid? ToWarehouseOID { get; set; }

    [SooColumn("ToWarehouseName", Length = 128, CanBeNull = true, Caption = "调入仓库名称")]
    public string? ToWarehouseName { get; set; }

    [SooColumn("AccountOID", CanBeNull = true)]
    public Guid? AccountOID { get; set; }

    [SooColumn("AccountName", Length = 128, CanBeNull = true)]
    public string? AccountName { get; set; }

    [SooColumn("Amount", CanBeNull = true)]
    public decimal? Amount { get; set; }
    [SooColumn("TotalCount", CanBeNull = true)]
    public decimal? TotalCount { get; set; }
    [SooColumn("TotalProductPrice", CanBeNull = true)]
    public decimal? TotalProductPrice { get; set; }
    [SooColumn("TotalTaxPrice", CanBeNull = true)]
    public decimal? TotalTaxPrice { get; set; }
    [SooColumn("DiscountPercent", CanBeNull = true)]
    public decimal? DiscountPercent { get; set; }
    [SooColumn("DiscountPrice", CanBeNull = true)]
    public decimal? DiscountPrice { get; set; }
    [SooColumn("DepositPrice", CanBeNull = true)]
    public decimal? DepositPrice { get; set; }
    [SooColumn("FileUrl", Length = 500, CanBeNull = true)]
    public string? FileUrl { get; set; }

    [SooColumn("PaidAmount", CanBeNull = true)]
    public decimal? PaidAmount { get; set; }

    [SooColumn("Remark", Length = 500, CanBeNull = true)]
    public string? Remark { get; set; }

    [SooColumn("BillDate", CanBeNull = true)]
    public DateTime? BillDate { get; set; }

    [SooColumn("SourceBillOID", CanBeNull = true)]
    public Guid? SourceBillOID { get; set; }

    [SooColumn("SourceBillNo", Length = 40, CanBeNull = true)]
    public string? SourceBillNo { get; set; }

    [SooColumn("Posted", CanBeNull = true)]
    public int? Posted { get; set; }
}

