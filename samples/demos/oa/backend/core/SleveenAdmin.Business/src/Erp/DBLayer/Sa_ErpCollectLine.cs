using mooSQL.data;

namespace SleveenAdmin.Business.Erp.DBLayer;

[SooTable(Name = "Sa_ErpCollectLine", Caption = "收款单明细", Type = DBTableType.Table)]
public class Sa_ErpCollectLine
{
    [SooColumn("Sa_ErpCollectLineOID", IsPrimaryKey = true)]
    public Guid Sa_ErpCollectLineOID { get; set; }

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

    [SooColumn("HeaderOID", CanBeNull = true)]
    public Guid? HeaderOID { get; set; }

    [SooColumn("LineNo", CanBeNull = true)]
    public int? LineNo { get; set; }

    [SooColumn("ProductOID", CanBeNull = true)]
    public Guid? ProductOID { get; set; }

    [SooColumn("ProductCode", Length = 64, CanBeNull = true)]
    public string? ProductCode { get; set; }

    [SooColumn("ProductName", Length = 200, CanBeNull = true)]
    public string? ProductName { get; set; }

    [SooColumn("UnitName", Length = 40, CanBeNull = true)]
    public string? UnitName { get; set; }

    [SooColumn("Count", CanBeNull = true)]
    public decimal? Count { get; set; }

    [SooColumn("ProductPrice", CanBeNull = true)]
    public decimal? ProductPrice { get; set; }
    [SooColumn("TaxPercent", CanBeNull = true)]
    public decimal? TaxPercent { get; set; }
    [SooColumn("TaxPrice", CanBeNull = true)]
    public decimal? TaxPrice { get; set; }
    [SooColumn("Price", CanBeNull = true)]
    public decimal? Price { get; set; }

    [SooColumn("Amount", CanBeNull = true)]
    public decimal? Amount { get; set; }

    [SooColumn("Remark", Length = 500, CanBeNull = true)]
    public string? Remark { get; set; }

    [SooColumn("SourceLineOID", CanBeNull = true)]
    public Guid? SourceLineOID { get; set; }

    [SooColumn("SourceBillOID", CanBeNull = true, Caption = "来源出库单")]
    public Guid? SourceBillOID { get; set; }

    [SooColumn("SourceBillNo", Length = 40, CanBeNull = true)]
    public string? SourceBillNo { get; set; }

    [SooColumn("InCount", CanBeNull = true)]
    public decimal? InCount { get; set; }

    [SooColumn("OutCount", CanBeNull = true)]
    public decimal? OutCount { get; set; }

    [SooColumn("ReturnCount", CanBeNull = true)]
    public decimal? ReturnCount { get; set; }
}


