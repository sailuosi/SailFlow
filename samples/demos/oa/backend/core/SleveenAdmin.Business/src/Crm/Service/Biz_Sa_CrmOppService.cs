using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmOppService : BizServiceBase<BizSaCrmOppRow>
{
    public override string BizName => "Biz_Sa_CrmOpp";
    protected override string TableName => "Sa_CrmOpp";
    protected override string OidColumn => "Sa_CrmOppOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.OppName", "mtb.AccountName", "mtb.StageName"], input.Keyword.Trim());
    }

    public List<object> SimpleList()
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.Sa_CrmOppOID as id, mtb.OppName as code, mtb.OppName as name")
            .from("Sa_CrmOpp as mtb").whereIsOrNull("mtb.SYS_Deleted", 0).orderBy("mtb.OppName").query();
        var list = new List<object>();
        foreach (System.Data.DataRow r in dt.Rows)
            list.Add(new { id = r["id"]?.ToString(), code = r["code"]?.ToString(), name = r["name"]?.ToString() });
        return list;
    }

}
