using mooSQL.data;

namespace SleveenAdmin.Business.Erp.DBLayer;

[SooTable(Name = "Sa_ErpStock", Caption = "库存结存", Type = DBTableType.Table)]
public class Sa_ErpStock
{
    [SooColumn("Sa_ErpStockOID", IsPrimaryKey = true)]
    public Guid Sa_ErpStockOID { get; set; }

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

    [SooColumn("ProductCode", Length = 64, CanBeNull = true)]
    public string? ProductCode { get; set; }

    [SooColumn("ProductName", Length = 200, CanBeNull = true)]
    public string? ProductName { get; set; }

    [SooColumn("WarehouseOID", CanBeNull = true)]
    public Guid? WarehouseOID { get; set; }

    [SooColumn("WarehouseName", Length = 128, CanBeNull = true)]
    public string? WarehouseName { get; set; }

    [SooColumn("Count", CanBeNull = true)]
    public decimal? Count { get; set; }
}
