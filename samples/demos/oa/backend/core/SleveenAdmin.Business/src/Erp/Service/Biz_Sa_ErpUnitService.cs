using System.Data;
using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpUnitService : BizServiceBase<BizSaErpUnitRow>
{
    public override string BizName => "Biz_Sa_ErpUnit";

    protected override string TableName => ErpSchema.TableUnit;

    protected override string OidColumn => "Sa_ErpUnitOID";

    protected override string DefaultOrderBy => "mtb.Eu_Idx asc, mtb.SYS_Created desc";

    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        var kw = input.Keyword.Trim();
        kit.whereLikes(["mtb.Eu_Name", "mtb.Eu_Code"], kw);
    }

    public List<object> SimpleList()
    {
        var dt = Db.useSQL()
            .select("mtb.Sa_ErpUnitOID as id, mtb.Eu_Name as name, mtb.Eu_Code as code")
            .from($"{TableName} as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .orderBy("mtb.Eu_Name asc")
            .query();
        var list = new List<object>(dt.Rows.Count);
        foreach (DataRow r in dt.Rows)
            list.Add(new {
                id = r["id"]?.ToString(),
                name = r["name"]?.ToString(),
                code = r.Table.Columns.Contains("code") ? r["code"]?.ToString() : null
            });
        return list;
    }
}


