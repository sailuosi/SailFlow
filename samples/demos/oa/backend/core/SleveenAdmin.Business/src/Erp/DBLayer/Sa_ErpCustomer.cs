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

    [SooColumn("Cu_Address", Length = 200, CanBeNull = true)]
    public string? Cu_Address { get; set; }

    [SooColumn("Cu_Remark", Length = 200, CanBeNull = true)]
    public string? Cu_Remark { get; set; }
}
