using mooSQL.data;

namespace SleveenAdmin.Business.Erp.DBLayer;

[SooTable(ErpSchema.TableVendor, Caption = "供应商")]
public class Sa_ErpVendor
{
    [SooColumn("Sa_ErpVendorOID", IsPrimaryKey = true)]
    public Guid Sa_ErpVendorOID { get; set; }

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

    [SooColumn("Ev_Code", Length = 50, CanBeNull = true)]
    public string? Ev_Code { get; set; }

    [SooColumn("Ev_Name", Length = 200, CanBeNull = true)]
    public string? Ev_Name { get; set; }

    [SooColumn("Ev_Contact", Length = 100, CanBeNull = true)]
    public string? Ev_Contact { get; set; }

    [SooColumn("Ev_Mobile", Length = 40, CanBeNull = true)]
    public string? Ev_Mobile { get; set; }

    [SooColumn("Ev_Address", Length = 200, CanBeNull = true)]
    public string? Ev_Address { get; set; }

    [SooColumn("Ev_Remark", Length = 200, CanBeNull = true)]
    public string? Ev_Remark { get; set; }
}
