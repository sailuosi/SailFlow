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

    /// <summary>选择器轻量快搜（top N，非分页 qlist）。</summary>
    public List<BizSaCrmAccountRow> LoadSelector(string? keyword, int top = 50)
    {
        if (top <= 0 || top > 50) top = 50;
        var kit = Db.useSQL();
        kit.select("mtb.Sa_CrmAccountOID, mtb.AccountName, mtb.Industry, mtb.OwnerName, mtb.InPool")
            .from("Sa_CrmAccount as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0);
        if (!string.IsNullOrWhiteSpace(keyword))
            kit.whereLikes(["mtb.AccountName", "mtb.Industry", "mtb.OwnerName"], keyword.Trim());
        var dt = kit.orderBy("mtb.AccountName").top(top).query();
        return Db.toList<BizSaCrmAccountRow>(dt);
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
