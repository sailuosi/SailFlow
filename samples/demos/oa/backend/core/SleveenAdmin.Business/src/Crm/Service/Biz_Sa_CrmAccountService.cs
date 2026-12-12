using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmAccountService : BizServiceBase<BizSaCrmAccountRow>
{
    public override string BizName => "Biz_Sa_CrmAccount";
    protected override string TableName => "Sa_CrmAccount";
    protected override string OidColumn => "Sa_CrmAccountOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.AccountName", "mtb.Industry", "mtb.OwnerName"], input.Keyword.Trim());
    }
    public List<object> SimpleList()
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.Sa_CrmAccountOID as id, mtb.AccountName as code, mtb.AccountName as name")
            .from("Sa_CrmAccount as mtb").whereIsOrNull("mtb.SYS_Deleted", 0).where("mtb.InPool", 0)
            .orderBy("mtb.AccountName").query();
        var list = new List<object>();
        foreach (System.Data.DataRow r in dt.Rows)
            list.Add(new { id = r["id"]?.ToString(), code = r["code"]?.ToString(), name = r["name"]?.ToString() });
        return list;
    }
    public BizSaCrmAccountRow? Claim(Guid id, string ownerId, string ownerName)
    {
        var row = LoadRowById(id);
        if (row == null || (row.InPool ?? 0) != 1) return null;
        row.InPool = 0;
        row.OwnerId = ownerId;
        row.OwnerName = ownerName;
        SaveList([row]);
        return row;
    }
    public BizSaCrmAccountRow? Release(Guid id)
    {
        var row = LoadRowById(id);
        if (row == null) return null;
        row.InPool = 1;
        row.OwnerId = "";
        row.OwnerName = "";
        SaveList([row]);
        return row;
    }
}
