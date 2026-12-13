using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmPoolConfigService : BizServiceBase<BizSaCrmPoolConfigRow>
{
    public override string BizName => "Biz_Sa_CrmPoolConfig";
    protected override string TableName => "Sa_CrmPoolConfig";
    protected override string OidColumn => "Sa_CrmPoolConfigOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input) { }

    public BizSaCrmPoolConfigRow GetOrCreate()
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.*").from("Sa_CrmPoolConfig as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0).top(1).query();
        var list = Db.toList<BizSaCrmPoolConfigRow>(dt);
        if (list.Count > 0) return list[0];
        var row = new BizSaCrmPoolConfigRow
        {
            Enabled = 0,
            ContactExpireDays = 30,
            DealExpireDays = 90,
            NotifyEnabled = 0,
            NotifyDays = 3
        };
        SaveList([row]);
        return row;
    }

    public BizSaCrmPoolConfigRow SaveSingleton(BizSaCrmPoolConfigRow row)
    {
        var cur = GetOrCreate();
        row.Sa_CrmPoolConfigOID = cur.Sa_CrmPoolConfigOID;
        SaveList([row]);
        return row;
    }
}
