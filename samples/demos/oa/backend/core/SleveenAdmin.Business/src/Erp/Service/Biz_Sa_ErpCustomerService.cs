using System.Data;
using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpCustomerService : BizServiceBase<BizSaErpCustomerRow>
{
    public override string BizName => "Biz_Sa_ErpCustomer";

    protected override string TableName => ErpSchema.TableCustomer;

    protected override string OidColumn => "Sa_ErpCustomerOID";

    protected override string DefaultOrderBy => "mtb.SYS_Created desc";

    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        var kw = input.Keyword.Trim();
        kit.whereLikes(["mtb.Cu_Code", "mtb.Cu_Name", "mtb.Cu_Contact", "mtb.Cu_Mobile"], kw);
    }

    public List<object> SimpleList()
    {
        var dt = Db.useSQL()
            .select("mtb.Sa_ErpCustomerOID as id, mtb.Cu_Name as name, mtb.Cu_Code as code")
            .from($"{TableName} as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .orderBy("mtb.Cu_Name asc")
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


