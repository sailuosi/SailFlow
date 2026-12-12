using mooSQL.data;

namespace SleveenAdmin.Business.Erp.DBLayer;

[SooTable(ErpSchema.TableUnit, Caption = "计量单位")]
public class Sa_ErpUnit
{
    [SooColumn("Sa_ErpUnitOID", IsPrimaryKey = true)]
    public Guid Sa_ErpUnitOID { get; set; }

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

    [SooColumn("Eu_Code", Length = 50, CanBeNull = true)]
    public string? Eu_Code { get; set; }

    [SooColumn("Eu_Name", Length = 100, CanBeNull = true)]
    public string? Eu_Name { get; set; }

    [SooColumn("Eu_Idx", CanBeNull = true)]
    public int? Eu_Idx { get; set; }
}
