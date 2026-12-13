using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmOppLine", Caption = "商机产品", Type = DBTableType.Table)]
public class Sa_CrmOppLine
{
    [SooColumn("Sa_CrmOppLineOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmOppLineOID { get; set; }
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
    [SooColumn("OppOID", CanBeNull = true)]
    public Guid? OppOID { get; set; }
    [SooColumn("SkuOID", CanBeNull = true)]
    public Guid? SkuOID { get; set; }
    [SooColumn("SkuName", Length = 200, CanBeNull = true)]
    public string? SkuName { get; set; }
    [SooColumn("ProductPrice", CanBeNull = true)]
    public decimal? ProductPrice { get; set; }
    [SooColumn("Price", CanBeNull = true)]
    public decimal? Price { get; set; }
    [SooColumn("Count", CanBeNull = true)]
    public decimal? Count { get; set; }
    [SooColumn("Amount", CanBeNull = true)]
    public decimal? Amount { get; set; }
}
