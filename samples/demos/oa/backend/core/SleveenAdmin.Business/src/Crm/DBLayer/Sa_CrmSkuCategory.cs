using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmSkuCategory", Caption = "产品分类", Type = DBTableType.Table)]
public class Sa_CrmSkuCategory
{
    [SooColumn("Sa_CrmSkuCategoryOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmSkuCategoryOID { get; set; }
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
    [SooColumn("CategoryName", Length = 128, CanBeNull = true)]
    public string? CategoryName { get; set; }
    [SooColumn("ParentOID", CanBeNull = true)]
    public Guid? ParentOID { get; set; }
}
