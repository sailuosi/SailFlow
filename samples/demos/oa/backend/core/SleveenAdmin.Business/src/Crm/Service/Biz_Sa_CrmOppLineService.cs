using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmOppLineService : BizServiceBase<BizSaCrmOppLineRow>
{
    public override string BizName => "Biz_Sa_CrmOppLine";
    protected override string TableName => "Sa_CrmOppLine";
    protected override string OidColumn => "Sa_CrmOppLineOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.SkuName"], input.Keyword.Trim());
    }

    public List<BizSaCrmOppLineRow> ListByOpp(Guid oppId)
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.*").from("Sa_CrmOppLine as mtb")
            .where("mtb.OppOID", oppId).whereIsOrNull("mtb.SYS_Deleted", 0).query();
        return Db.toList<BizSaCrmOppLineRow>(dt);
    }
}
