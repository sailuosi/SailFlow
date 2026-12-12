using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmSkuService : BizServiceBase<BizSaCrmSkuRow>
{
    public override string BizName => "Biz_Sa_CrmSku";
    protected override string TableName => "Sa_CrmSku";
    protected override string OidColumn => "Sa_CrmSkuOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.SkuCode", "mtb.SkuName"], input.Keyword.Trim());
    }

    public List<object> SimpleList()
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.Sa_CrmSkuOID as id, mtb.SkuCode as code, mtb.SkuName as name")
            .from("Sa_CrmSku as mtb").whereIsOrNull("mtb.SYS_Deleted", 0).orderBy("mtb.SkuName").query();
        var list = new List<object>();
        foreach (System.Data.DataRow r in dt.Rows)
            list.Add(new { id = r["id"]?.ToString(), code = r["code"]?.ToString(), name = r["name"]?.ToString() });
        return list;
    }

}
