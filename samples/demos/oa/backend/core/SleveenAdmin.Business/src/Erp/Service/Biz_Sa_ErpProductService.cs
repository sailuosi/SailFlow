using System.Data;
using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpProductService : BizServiceBase<BizSaErpProductRow>
{
    public override string BizName => "Biz_Sa_ErpProduct";

    protected override string TableName => ErpSchema.TableProduct;

    protected override string OidColumn => "Sa_ErpProductOID";

    protected override string DefaultOrderBy => "mtb.SYS_Created desc";

    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        var kw = input.Keyword.Trim();
        kit.whereLikes(["mtb.Ep_Code", "mtb.Ep_Name", "mtb.Ep_Spec", "mtb.Ep_Remark"], kw);
    }

    public List<object> SimpleList()
    {
        var dt = Db.useSQL()
            .select("mtb.Sa_ErpProductOID as id, mtb.Ep_Name as name")
            .from($"{TableName} as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .orderBy("mtb.Ep_Name asc")
            .query();
        var list = new List<object>(dt.Rows.Count);
        foreach (DataRow r in dt.Rows)
            list.Add(new { id = r["id"]?.ToString(), name = r["name"]?.ToString() });
        return list;
    }
}
