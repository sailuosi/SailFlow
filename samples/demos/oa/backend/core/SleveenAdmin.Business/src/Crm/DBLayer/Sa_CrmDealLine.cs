using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmDealLine", Caption = "合同明细", Type = DBTableType.Table)]
public class Sa_CrmDealLine
{
    [SooColumn("Sa_CrmDealLineOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmDealLineOID { get; set; }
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
    [SooColumn("HeaderOID", CanBeNull = true)]
    public Guid? HeaderOID { get; set; }
    [SooColumn("LineNo", CanBeNull = true)]
    public int? LineNo { get; set; }
    [SooColumn("SkuOID", CanBeNull = true)]
    public Guid? SkuOID { get; set; }
    [SooColumn("SkuName", Length = 200, CanBeNull = true)]
    public string? SkuName { get; set; }
    [SooColumn("ProductPrice", CanBeNull = true)]
    public decimal? ProductPrice { get; set; }
    [SooColumn("Count", CanBeNull = true)]
    public decimal? Count { get; set; }
    [SooColumn("Price", CanBeNull = true)]
    public decimal? Price { get; set; }
    [SooColumn("DiscountPct", CanBeNull = true)]
    public decimal? DiscountPct { get; set; }
    [SooColumn("Amount", CanBeNull = true)]
    public decimal? Amount { get; set; }
    [SooColumn("Remark", Length = 500, CanBeNull = true)]
    public string? Remark { get; set; }
}
