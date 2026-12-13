using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmLeadService : BizServiceBase<BizSaCrmLeadRow>
{
    readonly BizSaCrmAccountService _accounts;
    readonly BizSaCrmContactService _contacts;
    readonly BizSaCrmPermissionService _perms;
    public BizSaCrmLeadService(BizSaCrmAccountService accounts, BizSaCrmContactService contacts, BizSaCrmPermissionService perms)
    {
        _accounts = accounts;
        _contacts = contacts;
        _perms = perms;
    }
    public override string BizName => "Biz_Sa_CrmLead";
    protected override string TableName => "Sa_CrmLead";
    protected override string OidColumn => "Sa_CrmLeadOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.LeadName", "mtb.Mobile", "mtb.Source", "mtb.Email"], input.Keyword.Trim());
    }
    public List<object> SimpleList()
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.Sa_CrmLeadOID as id, mtb.LeadName as code, mtb.LeadName as name")
            .from("Sa_CrmLead as mtb").whereIsOrNull("mtb.SYS_Deleted", 0).orderBy("mtb.LeadName").query();
        var list = new List<object>();
        foreach (System.Data.DataRow r in dt.Rows)
            list.Add(new { id = r["id"]?.ToString(), code = r["code"]?.ToString(), name = r["name"]?.ToString() });
        return list;
    }
    public (BizSaCrmAccountRow? account, string? error) ConvertToAccount(Guid leadId, string ownerId, string ownerName, bool createContact = true)
    {
        var lead = LoadRowById(leadId);
        if (lead == null) return (null, "not found");
        if ((lead.Converted ?? 0) == 1) return (null, "already converted");
        var acc = new BizSaCrmAccountRow
        {
            AccountName = lead.LeadName,
            Mobile = lead.Mobile,
            Telephone = lead.Telephone,
            QQ = lead.QQ,
            Wechat = lead.Wechat,
            Email = lead.Email,
            AreaId = lead.AreaId,
            DetailAddress = lead.DetailAddress,
            IndustryId = lead.IndustryId,
            Level = lead.Level,
            Source = lead.SourceId,
            OwnerId = ownerId,
            OwnerName = ownerName,
            OwnerTime = DateTime.Now,
            InPool = 0,
            FollowUpStatus = lead.FollowUpStatus,
            ContactLastTime = lead.ContactLastTime,
            ContactLastContent = lead.ContactLastContent,
            ContactNextTime = lead.ContactNextTime,
            Remark = lead.Remark
        };
        _accounts.SaveList([acc]);
        if (acc.Sa_CrmAccountOID is Guid aoid)
            _perms.EnsureOwner(CrmBizTypes.Customer, aoid, ownerId, ownerName);
        if (createContact && !string.IsNullOrWhiteSpace(lead.LeadName))
        {
            _contacts.SaveList([new BizSaCrmContactRow
            {
                AccountOID = acc.Sa_CrmAccountOID,
                AccountName = acc.AccountName,
                ContactName = lead.LeadName,
                Mobile = lead.Mobile,
                Telephone = lead.Telephone,
                Email = lead.Email,
                QQ = lead.QQ,
                Wechat = lead.Wechat,
                Master = 1,
                OwnerId = ownerId,
                OwnerName = ownerName
            }]);
        }
        lead.Converted = 1;
        lead.AccountOID = acc.Sa_CrmAccountOID;
        SaveList([lead]);
        return (acc, null);
    }
}
