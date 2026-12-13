using mooSQL.data;

namespace SleveenAdmin.Business.Erp.DBLayer;

[SooTable(ErpSchema.TableAccount, Caption = "结算账户")]
public class Sa_ErpAccount
{
    [SooColumn("Sa_ErpAccountOID", IsPrimaryKey = true)]
    public Guid Sa_ErpAccountOID { get; set; }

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

    [SooColumn("Ea_Code", Length = 50, CanBeNull = true)]
    public string? Ea_Code { get; set; }

    [SooColumn("Ea_Name", Length = 100, CanBeNull = true)]
    public string? Ea_Name { get; set; }

    [SooColumn("Ea_No", Length = 64, CanBeNull = true)]
    public string? Ea_No { get; set; }

    [SooColumn("Ea_Status", CanBeNull = true)]
    public int? Ea_Status { get; set; }

    [SooColumn("Ea_Sort", CanBeNull = true)]
    public int? Ea_Sort { get; set; }

    [SooColumn("Ea_Default", CanBeNull = true)]
    public int? Ea_Default { get; set; }

    [SooColumn("Ea_Remark", Length = 500, CanBeNull = true)]
    public string? Ea_Remark { get; set; }
}
