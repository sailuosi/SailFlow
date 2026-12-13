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
        kit.whereLikes(["mtb.Ep_Code", "mtb.Ep_Name", "mtb.Ep_BarCode", "mtb.Ep_Spec", "mtb.Ep_Remark"], kw);
    }

    public List<object> SimpleList()
    {
        var dt = Db.useSQL()
            .select("mtb.Sa_ErpProductOID as id, mtb.Ep_Name as name, mtb.Ep_Code as code, mtb.Ep_Price as price, mtb.Ep_PurchasePrice as purchasePrice, mtb.Ep_SalePrice as salePrice, mtb.Ep_UnitName as unitName")
            .from($"{TableName} as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .orderBy("mtb.Ep_Name asc")
            .query();
        var list = new List<object>(dt.Rows.Count);
        foreach (DataRow r in dt.Rows)
            list.Add(new {
                id = r["id"]?.ToString(),
                name = r["name"]?.ToString(),
                code = r["code"]?.ToString(),
                price = r["price"],
                purchasePrice = r["purchasePrice"],
                salePrice = r["salePrice"],
                unitName = r["unitName"]?.ToString()
            });
        return list;
    }
}


