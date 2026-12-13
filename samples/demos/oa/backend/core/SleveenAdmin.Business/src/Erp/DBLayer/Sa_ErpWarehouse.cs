using mooSQL.data;

namespace SleveenAdmin.Business.Erp.DBLayer;

[SooTable(ErpSchema.TableWarehouse, Caption = "仓库")]
public class Sa_ErpWarehouse
{
    [SooColumn("Sa_ErpWarehouseOID", IsPrimaryKey = true)]
    public Guid Sa_ErpWarehouseOID { get; set; }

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

    [SooColumn("Ew_Code", Length = 50, CanBeNull = true)]
    public string? Ew_Code { get; set; }

    [SooColumn("Ew_Name", Length = 100, CanBeNull = true)]
    public string? Ew_Name { get; set; }

    [SooColumn("Ew_Address", Length = 200, CanBeNull = true)]
    public string? Ew_Address { get; set; }

    [SooColumn("Ew_Status", CanBeNull = true)]
    public int? Ew_Status { get; set; }

    [SooColumn("Ew_Sort", CanBeNull = true)]
    public int? Ew_Sort { get; set; }

    [SooColumn("Ew_Default", CanBeNull = true)]
    public int? Ew_Default { get; set; }

    [SooColumn("Ew_Remark", Length = 500, CanBeNull = true)]
    public string? Ew_Remark { get; set; }
}
