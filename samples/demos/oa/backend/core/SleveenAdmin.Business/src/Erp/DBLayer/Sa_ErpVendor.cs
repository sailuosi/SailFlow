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

    [SooColumn("Ev_Telephone", Length = 40, CanBeNull = true)]
    public string? Ev_Telephone { get; set; }

    [SooColumn("Ev_Email", Length = 128, CanBeNull = true)]
    public string? Ev_Email { get; set; }

    [SooColumn("Ev_Fax", Length = 40, CanBeNull = true)]
    public string? Ev_Fax { get; set; }

    [SooColumn("Ev_Address", Length = 200, CanBeNull = true)]
    public string? Ev_Address { get; set; }

    [SooColumn("Ev_Status", CanBeNull = true)]
    public int? Ev_Status { get; set; }

    [SooColumn("Ev_Sort", CanBeNull = true)]
    public int? Ev_Sort { get; set; }

    [SooColumn("Ev_TaxNo", Length = 64, CanBeNull = true)]
    public string? Ev_TaxNo { get; set; }

    [SooColumn("Ev_TaxPercent", Precision = 18, Scale = 4, CanBeNull = true)]
    public decimal? Ev_TaxPercent { get; set; }

    [SooColumn("Ev_BankName", Length = 128, CanBeNull = true)]
    public string? Ev_BankName { get; set; }

    [SooColumn("Ev_BankAccount", Length = 64, CanBeNull = true)]
    public string? Ev_BankAccount { get; set; }

    [SooColumn("Ev_BankAddress", Length = 200, CanBeNull = true)]
    public string? Ev_BankAddress { get; set; }

    [SooColumn("Ev_Remark", Length = 500, CanBeNull = true)]
    public string? Ev_Remark { get; set; }
}
