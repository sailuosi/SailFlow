using System.Data;
using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpCategoryService : BizServiceBase<BizSaErpCategoryRow>
{
    public override string BizName => "Biz_Sa_ErpCategory";

    protected override string TableName => ErpSchema.TableCategory;

    protected override string OidColumn => "Sa_ErpCategoryOID";

    protected override string DefaultOrderBy => "mtb.Ec_Idx asc, mtb.SYS_Created desc";

    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        var kw = input.Keyword.Trim();
        kit.whereLikes(["mtb.Ec_Name", "mtb.Ec_Code", "mtb.Ec_Remark"], kw);
    }

    public List<object> SimpleList()
    {
        var dt = Db.useSQL()
            .select("mtb.Sa_ErpCategoryOID as id, mtb.Ec_Name as name, mtb.Ec_Code as code")
            .from($"{TableName} as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .orderBy("mtb.Ec_Idx asc, mtb.Ec_Name asc")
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


