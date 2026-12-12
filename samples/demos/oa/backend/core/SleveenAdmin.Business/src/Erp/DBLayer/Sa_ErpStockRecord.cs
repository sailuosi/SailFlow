using mooSQL.data;

namespace SleveenAdmin.Business.Erp.DBLayer;

[SooTable(Name = "Sa_ErpStockRecord", Caption = "库存流水", Type = DBTableType.Table)]
public class Sa_ErpStockRecord
{
    [SooColumn("Sa_ErpStockRecordOID", IsPrimaryKey = true)]
    public Guid Sa_ErpStockRecordOID { get; set; }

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

    [SooColumn("ProductOID", CanBeNull = true)]
    public Guid? ProductOID { get; set; }

    [SooColumn("ProductName", Length = 200, CanBeNull = true)]
    public string? ProductName { get; set; }

    [SooColumn("WarehouseOID", CanBeNull = true)]
    public Guid? WarehouseOID { get; set; }

    [SooColumn("WarehouseName", Length = 128, CanBeNull = true)]
    public string? WarehouseName { get; set; }

    [SooColumn("Delta", CanBeNull = true)]
    public decimal? Delta { get; set; }

    [SooColumn("AfterCount", CanBeNull = true)]
    public decimal? AfterCount { get; set; }

    [SooColumn("BillOID", CanBeNull = true)]
    public Guid? BillOID { get; set; }

    [SooColumn("BillNo", Length = 40, CanBeNull = true)]
    public string? BillNo { get; set; }

    [SooColumn("BillType", Length = 32, CanBeNull = true)]
    public string? BillType { get; set; }

    [SooColumn("Remark", Length = 500, CanBeNull = true)]
    public string? Remark { get; set; }
}
