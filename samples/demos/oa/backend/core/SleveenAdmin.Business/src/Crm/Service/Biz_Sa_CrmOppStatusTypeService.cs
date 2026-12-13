using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmOppStatusTypeService : BizServiceBase<BizSaCrmOppStatusTypeRow>
{
    public override string BizName => "Biz_Sa_CrmOppStatusType";
    protected override string TableName => "Sa_CrmOppStatusType";
    protected override string OidColumn => "Sa_CrmOppStatusTypeOID";
    protected override string DefaultOrderBy => "mtb.TypeName";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.TypeName"], input.Keyword.Trim());
    }
    public List<object> SimpleList()
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.Sa_CrmOppStatusTypeOID as id, mtb.TypeName as code, mtb.TypeName as name")
            .from("Sa_CrmOppStatusType as mtb").whereIsOrNull("mtb.SYS_Deleted", 0).orderBy("mtb.TypeName").query();
        var list = new List<object>();
        foreach (System.Data.DataRow r in dt.Rows)
            list.Add(new { id = r["id"]?.ToString(), code = r["code"]?.ToString(), name = r["name"]?.ToString() });
        return list;
    }
}
