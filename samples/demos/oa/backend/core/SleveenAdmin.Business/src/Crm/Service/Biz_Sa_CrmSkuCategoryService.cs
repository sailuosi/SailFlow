using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmSkuCategoryService : BizServiceBase<BizSaCrmSkuCategoryRow>
{
    public override string BizName => "Biz_Sa_CrmSkuCategory";
    protected override string TableName => "Sa_CrmSkuCategory";
    protected override string OidColumn => "Sa_CrmSkuCategoryOID";
    protected override string DefaultOrderBy => "mtb.CategoryName";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.CategoryName"], input.Keyword.Trim());
    }
    public List<object> SimpleList()
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.Sa_CrmSkuCategoryOID as id, mtb.CategoryName as code, mtb.CategoryName as name")
            .from("Sa_CrmSkuCategory as mtb").whereIsOrNull("mtb.SYS_Deleted", 0).orderBy("mtb.CategoryName").query();
        var list = new List<object>();
        foreach (System.Data.DataRow r in dt.Rows)
            list.Add(new { id = r["id"]?.ToString(), code = r["code"]?.ToString(), name = r["name"]?.ToString() });
        return list;
    }
}
