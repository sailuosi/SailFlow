using System.Data;
using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpVendorService : BizServiceBase<BizSaErpVendorRow>
{
    public override string BizName => "Biz_Sa_ErpVendor";

    protected override string TableName => ErpSchema.TableVendor;

    protected override string OidColumn => "Sa_ErpVendorOID";

    protected override string DefaultOrderBy => "mtb.SYS_Created desc";

    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        var kw = input.Keyword.Trim();
        kit.whereLikes(["mtb.Ev_Code", "mtb.Ev_Name", "mtb.Ev_Contact", "mtb.Ev_Mobile"], kw);
    }

    public List<object> SimpleList()
    {
        var dt = Db.useSQL()
            .select("mtb.Sa_ErpVendorOID as id, mtb.Ev_Name as name, mtb.Ev_Code as code")
            .from($"{TableName} as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .orderBy("mtb.Ev_Name asc")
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


