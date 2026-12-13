using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmDealConfigService : BizServiceBase<BizSaCrmDealConfigRow>
{
    public override string BizName => "Biz_Sa_CrmDealConfig";
    protected override string TableName => "Sa_CrmDealConfig";
    protected override string OidColumn => "Sa_CrmDealConfigOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input) { }

    public BizSaCrmDealConfigRow GetOrCreate()
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.*").from("Sa_CrmDealConfig as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0).top(1).query();
        var list = Db.toList<BizSaCrmDealConfigRow>(dt);
        if (list.Count > 0) return list[0];
        var row = new BizSaCrmDealConfigRow { NotifyEnabled = 0, NotifyDays = 7 };
        SaveList([row]);
        return row;
    }

    public BizSaCrmDealConfigRow SaveSingleton(BizSaCrmDealConfigRow row)
    {
        var cur = GetOrCreate();
        row.Sa_CrmDealConfigOID = cur.Sa_CrmDealConfigOID;
        SaveList([row]);
        return row;
    }
}
