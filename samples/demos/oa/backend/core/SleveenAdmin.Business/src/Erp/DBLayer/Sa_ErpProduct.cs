using mooSQL.data;

namespace SleveenAdmin.Business.Erp.DBLayer;

[SooTable(ErpSchema.TableProduct, Caption = "商品")]
public class Sa_ErpProduct
{
    [SooColumn("Sa_ErpProductOID", IsPrimaryKey = true)]
    public Guid Sa_ErpProductOID { get; set; }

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

    [SooColumn("Ep_Code", Length = 50, CanBeNull = true)]
    public string? Ep_Code { get; set; }

    [SooColumn("Ep_Name", Length = 200, CanBeNull = true)]
    public string? Ep_Name { get; set; }

    [SooColumn("Ep_BarCode", Length = 64, CanBeNull = true)]
    public string? Ep_BarCode { get; set; }

    [SooColumn("Ep_CategoryOID", CanBeNull = true)]
    public Guid? Ep_CategoryOID { get; set; }

    [SooColumn("Ep_CategoryName", Length = 128, CanBeNull = true)]
    public string? Ep_CategoryName { get; set; }

    [SooColumn("Ep_UnitOID", CanBeNull = true)]
    public Guid? Ep_UnitOID { get; set; }

    [SooColumn("Ep_UnitName", Length = 40, CanBeNull = true)]
    public string? Ep_UnitName { get; set; }

    [SooColumn("Ep_Status", CanBeNull = true)]
    public int? Ep_Status { get; set; }

    [SooColumn("Ep_Price", Precision = 18, Scale = 2, CanBeNull = true)]
    public decimal? Ep_Price { get; set; }

    [SooColumn("Ep_PurchasePrice", Precision = 18, Scale = 2, CanBeNull = true)]
    public decimal? Ep_PurchasePrice { get; set; }

    [SooColumn("Ep_SalePrice", Precision = 18, Scale = 2, CanBeNull = true)]
    public decimal? Ep_SalePrice { get; set; }

    [SooColumn("Ep_MinPrice", Precision = 18, Scale = 2, CanBeNull = true)]
    public decimal? Ep_MinPrice { get; set; }

    [SooColumn("Ep_Spec", Length = 200, CanBeNull = true)]
    public string? Ep_Spec { get; set; }

    [SooColumn("Ep_ExpiryDay", CanBeNull = true)]
    public int? Ep_ExpiryDay { get; set; }

    [SooColumn("Ep_Weight", Precision = 18, Scale = 4, CanBeNull = true)]
    public decimal? Ep_Weight { get; set; }

    [SooColumn("Ep_Remark", Length = 500, CanBeNull = true)]
    public string? Ep_Remark { get; set; }
}
