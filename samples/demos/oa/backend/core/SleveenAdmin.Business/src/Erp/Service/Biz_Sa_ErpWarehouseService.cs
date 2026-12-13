using System.Data;
using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpWarehouseService : BizServiceBase<BizSaErpWarehouseRow>
{
    public override string BizName => "Biz_Sa_ErpWarehouse";

    protected override string TableName => ErpSchema.TableWarehouse;

    protected override string OidColumn => "Sa_ErpWarehouseOID";

    protected override string DefaultOrderBy => "mtb.SYS_Created desc";

    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        var kw = input.Keyword.Trim();
        kit.whereLikes(["mtb.Ew_Code", "mtb.Ew_Name", "mtb.Ew_Address"], kw);
    }

    public List<object> SimpleList()
    {
        var dt = Db.useSQL()
            .select("mtb.Sa_ErpWarehouseOID as id, mtb.Ew_Name as name, mtb.Ew_Code as code")
            .from($"{TableName} as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .orderBy("mtb.Ew_Name asc")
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


