using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmOppStageService : BizServiceBase<BizSaCrmOppStageRow>
{
    public override string BizName => "Biz_Sa_CrmOppStage";
    protected override string TableName => "Sa_CrmOppStage";
    protected override string OidColumn => "Sa_CrmOppStageOID";
    protected override string DefaultOrderBy => "mtb.SortNo, mtb.StageName";

    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.StageName"], input.Keyword.Trim());
    }

    public List<object> SimpleList()
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.Sa_CrmOppStageOID as id, mtb.StageName as code, mtb.StageName as name")
            .from("Sa_CrmOppStage as mtb").whereIsOrNull("mtb.SYS_Deleted", 0).orderBy("mtb.StageName").query();
        var list = new List<object>();
        foreach (System.Data.DataRow r in dt.Rows)
            list.Add(new { id = r["id"]?.ToString(), code = r["code"]?.ToString(), name = r["name"]?.ToString() });
        return list;
    }

}
