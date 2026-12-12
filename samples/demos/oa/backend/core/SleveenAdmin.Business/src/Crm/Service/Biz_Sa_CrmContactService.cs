using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmContactService : BizServiceBase<BizSaCrmContactRow>
{
    public override string BizName => "Biz_Sa_CrmContact";
    protected override string TableName => "Sa_CrmContact";
    protected override string OidColumn => "Sa_CrmContactOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.ContactName", "mtb.Mobile", "mtb.AccountName"], input.Keyword.Trim());
    }

    public List<object> SimpleList()
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.Sa_CrmContactOID as id, mtb.ContactName as code, mtb.ContactName as name")
            .from("Sa_CrmContact as mtb").whereIsOrNull("mtb.SYS_Deleted", 0).orderBy("mtb.ContactName").query();
        var list = new List<object>();
        foreach (System.Data.DataRow r in dt.Rows)
            list.Add(new { id = r["id"]?.ToString(), code = r["code"]?.ToString(), name = r["name"]?.ToString() });
        return list;
    }

}
