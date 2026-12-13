using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmSku", Caption = "CRM产品", Type = DBTableType.Table)]
public class Sa_CrmSku
{
    [SooColumn("Sa_CrmSkuOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmSkuOID { get; set; }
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
    [SooColumn("SkuCode", Length = 64, CanBeNull = true)]
    public string? SkuCode { get; set; }
    [SooColumn("SkuName", Length = 200, CanBeNull = true)]
    public string? SkuName { get; set; }
    [SooColumn("Unit", Length = 16, CanBeNull = true)]
    public string? Unit { get; set; }
    [SooColumn("Price", CanBeNull = true)]
    public decimal? Price { get; set; }
    [SooColumn("Status", CanBeNull = true)]
    public int? Status { get; set; }
    [SooColumn("CategoryOID", CanBeNull = true)]
    public Guid? CategoryOID { get; set; }
    [SooColumn("CategoryName", Length = 128, CanBeNull = true)]
    public string? CategoryName { get; set; }
    [SooColumn("OwnerId", Length = 64, CanBeNull = true)]
    public string? OwnerId { get; set; }
    [SooColumn("Description", Length = 1000, CanBeNull = true)]
    public string? Description { get; set; }
    [SooColumn("Remark", Length = 500, CanBeNull = true)]
    public string? Remark { get; set; }
}
