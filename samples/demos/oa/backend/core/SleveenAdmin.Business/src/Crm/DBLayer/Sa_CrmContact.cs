using mooSQL.data;
namespace SleveenAdmin.Business.Crm.DBLayer;
[SooTable(Name = "Sa_CrmContact", Caption = "联系人", Type = DBTableType.Table)]
public class Sa_CrmContact
{
    [SooColumn("Sa_CrmContactOID", IsPrimaryKey = true)]
    public Guid? Sa_CrmContactOID { get; set; }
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
    [SooColumn("AccountOID", CanBeNull = true)]
    public Guid? AccountOID { get; set; }
    [SooColumn("AccountName", Length = 200, CanBeNull = true)]
    public string? AccountName { get; set; }
    [SooColumn("ContactName", Length = 128, CanBeNull = true)]
    public string? ContactName { get; set; }
    [SooColumn("Mobile", Length = 32, CanBeNull = true)]
    public string? Mobile { get; set; }
    [SooColumn("Telephone", Length = 32, CanBeNull = true)]
    public string? Telephone { get; set; }
    [SooColumn("Email", Length = 128, CanBeNull = true)]
    public string? Email { get; set; }
    [SooColumn("QQ", Length = 32, CanBeNull = true)]
    public string? QQ { get; set; }
    [SooColumn("Wechat", Length = 64, CanBeNull = true)]
    public string? Wechat { get; set; }
    [SooColumn("Title", Length = 64, CanBeNull = true)]
    public string? Title { get; set; }
    [SooColumn("Post", Length = 64, CanBeNull = true)]
    public string? Post { get; set; }
    [SooColumn("Sex", CanBeNull = true)]
    public int? Sex { get; set; }
    [SooColumn("Master", CanBeNull = true)]
    public int? Master { get; set; }
    [SooColumn("ParentOID", CanBeNull = true)]
    public Guid? ParentOID { get; set; }
    [SooColumn("AreaId", CanBeNull = true)]
    public int? AreaId { get; set; }
    [SooColumn("DetailAddress", Length = 500, CanBeNull = true)]
    public string? DetailAddress { get; set; }
    [SooColumn("OwnerId", Length = 64, CanBeNull = true)]
    public string? OwnerId { get; set; }
    [SooColumn("OwnerName", Length = 128, CanBeNull = true)]
    public string? OwnerName { get; set; }
    [SooColumn("ContactLastTime", CanBeNull = true)]
    public DateTime? ContactLastTime { get; set; }
    [SooColumn("ContactLastContent", Length = 500, CanBeNull = true)]
    public string? ContactLastContent { get; set; }
    [SooColumn("ContactNextTime", CanBeNull = true)]
    public DateTime? ContactNextTime { get; set; }
    [SooColumn("Remark", Length = 500, CanBeNull = true)]
    public string? Remark { get; set; }
}
