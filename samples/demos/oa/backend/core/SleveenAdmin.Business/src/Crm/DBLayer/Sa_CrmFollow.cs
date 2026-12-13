using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmFollow", Caption = "跟进", Type = DBTableType.Table)]
public class Sa_CrmFollow
{
    [SooColumn("Sa_CrmFollowOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmFollowOID { get; set; }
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
    [SooColumn("BizKind", Length = 32, CanBeNull = true)]
    public string? BizKind { get; set; }
    [SooColumn("BizType", CanBeNull = true)]
    public int? BizType { get; set; }
    [SooColumn("BizOID", CanBeNull = true)]
    public Guid? BizOID { get; set; }
    [SooColumn("FollowType", CanBeNull = true)]
    public int? FollowType { get; set; }
    [SooColumn("Content", Length = 1000, CanBeNull = true)]
    public string? Content { get; set; }
    [SooColumn("NextAt", CanBeNull = true)]
    public DateTime? NextAt { get; set; }
    [SooColumn("PicUrls", Length = 1000, CanBeNull = true)]
    public string? PicUrls { get; set; }
    [SooColumn("FileUrls", Length = 1000, CanBeNull = true)]
    public string? FileUrls { get; set; }
    [SooColumn("OwnerId", Length = 64, CanBeNull = true)]
    public string? OwnerId { get; set; }
    [SooColumn("OwnerName", Length = 128, CanBeNull = true)]
    public string? OwnerName { get; set; }
}
