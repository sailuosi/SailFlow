using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmDealService : BizServiceBase<BizSaCrmDealRow>
{
    readonly BizSaCrmDealLineService _lines;
    public BizSaCrmDealService(BizSaCrmDealLineService lines) => _lines = lines;
    public override string BizName => "Biz_Sa_CrmDeal";
    protected override string TableName => "Sa_CrmDeal";
    protected override string OidColumn => "Sa_CrmDealOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.DealNo", "mtb.DealName", "mtb.AccountName"], input.Keyword.Trim());
    }
    public List<BizSaCrmDealLineRow> LoadLines(Guid headerId)
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.*").from("Sa_CrmDealLine as mtb")
            .where("mtb.HeaderOID", headerId).whereIsOrNull("mtb.SYS_Deleted", 0).orderBy("mtb.LineNo").query();
        return Db.toList<BizSaCrmDealLineRow>(dt);
    }
    public BizAffectedResult SaveFull(BizSaCrmDealRow header, List<BizSaCrmDealLineRow>? lines)
    {
        ArgumentNullException.ThrowIfNull(header);
        header.DocStatus ??= 0;
        if (string.IsNullOrWhiteSpace(header.DealNo))
            header.DealNo = "D" + DateTime.Now.ToString("yyyyMMddHHmmss");
        var saved = SaveList([header]);
        if (lines == null) return saved;
        var oid = header.Sa_CrmDealOID;
        if (oid == Guid.Empty) return saved;
        foreach (var ln in lines)
        {
            ln.HeaderOID = oid;
            if (ln.Amount == null && ln.Count != null && ln.Price != null)
                ln.Amount = ln.Count * ln.Price * (1m - (ln.DiscountPct ?? 0) / 100m);
        }
        _lines.SaveList(lines);
        return saved;
    }
}
