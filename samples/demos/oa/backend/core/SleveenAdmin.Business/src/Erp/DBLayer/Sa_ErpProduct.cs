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

    [SooColumn("Ep_CategoryOID", CanBeNull = true)]
    public Guid? Ep_CategoryOID { get; set; }

    [SooColumn("Ep_UnitOID", CanBeNull = true)]
    public Guid? Ep_UnitOID { get; set; }

    [SooColumn("Ep_Price", Precision = 18, Scale = 2, CanBeNull = true)]
    public decimal? Ep_Price { get; set; }

    [SooColumn("Ep_Spec", Length = 200, CanBeNull = true)]
    public string? Ep_Spec { get; set; }

    [SooColumn("Ep_Remark", Length = 200, CanBeNull = true)]
    public string? Ep_Remark { get; set; }
}
