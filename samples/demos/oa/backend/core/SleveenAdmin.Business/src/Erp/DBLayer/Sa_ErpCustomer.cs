using mooSQL.data;

namespace SleveenAdmin.Business.Erp.DBLayer;

/// <summary>客户。字段前缀用 Cu_，避免与分类 Ec_ 冲突。</summary>
[SooTable(ErpSchema.TableCustomer, Caption = "客户")]
public class Sa_ErpCustomer
{
    [SooColumn("Sa_ErpCustomerOID", IsPrimaryKey = true)]
    public Guid Sa_ErpCustomerOID { get; set; }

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

    [SooColumn("Cu_Code", Length = 50, CanBeNull = true)]
    public string? Cu_Code { get; set; }

    [SooColumn("Cu_Name", Length = 200, CanBeNull = true)]
    public string? Cu_Name { get; set; }

    [SooColumn("Cu_Contact", Length = 100, CanBeNull = true)]
    public string? Cu_Contact { get; set; }

    [SooColumn("Cu_Mobile", Length = 40, CanBeNull = true)]
    public string? Cu_Mobile { get; set; }

    [SooColumn("Cu_Telephone", Length = 40, CanBeNull = true)]
    public string? Cu_Telephone { get; set; }

    [SooColumn("Cu_Email", Length = 128, CanBeNull = true)]
    public string? Cu_Email { get; set; }

    [SooColumn("Cu_Fax", Length = 40, CanBeNull = true)]
    public string? Cu_Fax { get; set; }

    [SooColumn("Cu_Address", Length = 200, CanBeNull = true)]
    public string? Cu_Address { get; set; }

    [SooColumn("Cu_Status", CanBeNull = true)]
    public int? Cu_Status { get; set; }

    [SooColumn("Cu_Sort", CanBeNull = true)]
    public int? Cu_Sort { get; set; }

    [SooColumn("Cu_TaxNo", Length = 64, CanBeNull = true)]
    public string? Cu_TaxNo { get; set; }

    [SooColumn("Cu_TaxPercent", Precision = 18, Scale = 4, CanBeNull = true)]
    public decimal? Cu_TaxPercent { get; set; }

    [SooColumn("Cu_BankName", Length = 128, CanBeNull = true)]
    public string? Cu_BankName { get; set; }

    [SooColumn("Cu_BankAccount", Length = 64, CanBeNull = true)]
    public string? Cu_BankAccount { get; set; }

    [SooColumn("Cu_BankAddress", Length = 200, CanBeNull = true)]
    public string? Cu_BankAddress { get; set; }

    [SooColumn("Cu_Remark", Length = 500, CanBeNull = true)]
    public string? Cu_Remark { get; set; }
}
