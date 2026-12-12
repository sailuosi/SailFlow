using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmLeadService : BizServiceBase<BizSaCrmLeadRow>
{
    readonly BizSaCrmAccountService _accounts;
    public BizSaCrmLeadService(BizSaCrmAccountService accounts) => _accounts = accounts;
    public override string BizName => "Biz_Sa_CrmLead";
    protected override string TableName => "Sa_CrmLead";
    protected override string OidColumn => "Sa_CrmLeadOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.LeadName", "mtb.Mobile", "mtb.Source"], input.Keyword.Trim());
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
    public BizSaCrmAccountRow? ConvertToAccount(Guid leadId, string ownerId, string ownerName)
    {
        var lead = LoadRowById(leadId);
        if (lead == null || (lead.Converted ?? 0) == 1) return null;
        var acc = new BizSaCrmAccountRow
        {
            AccountName = lead.LeadName,
            OwnerId = ownerId,
            OwnerName = ownerName,
            InPool = 0,
            Remark = lead.Remark
        };
        _accounts.SaveList([acc]);
        lead.Converted = 1;
        lead.AccountOID = acc.Sa_CrmAccountOID;
        SaveList([lead]);
        return acc;
    }
}
