using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmOppService : BizServiceBase<BizSaCrmOppRow>
{
    readonly BizSaCrmOppLineService _lines;
    public BizSaCrmOppService(BizSaCrmOppLineService lines) => _lines = lines;
    public override string BizName => "Biz_Sa_CrmOpp";
    protected override string TableName => "Sa_CrmOpp";
    protected override string OidColumn => "Sa_CrmOppOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.OppName", "mtb.AccountName", "mtb.StageName"], input.Keyword.Trim());
    }

    public List<object> SimpleList()
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.Sa_CrmOppOID as id, mtb.OppName as code, mtb.OppName as name")
            .from("Sa_CrmOpp as mtb").whereIsOrNull("mtb.SYS_Deleted", 0).orderBy("mtb.OppName").query();
        var list = new List<object>();
        foreach (System.Data.DataRow r in dt.Rows)
            list.Add(new { id = r["id"]?.ToString(), code = r["code"]?.ToString(), name = r["name"]?.ToString() });
        return list;
    }

    public List<BizSaCrmOppLineRow> LoadLines(Guid oppId) => _lines.ListByOpp(oppId);

    public BizAffectedResult SaveFull(BizSaCrmOppRow header, List<BizSaCrmOppLineRow>? lines)
    {
        ArgumentNullException.ThrowIfNull(header);
        if (lines != null)
        {
            decimal productTotal = 0;
            foreach (var ln in lines)
            {
                ln.Amount ??= (ln.Count ?? 0) * (ln.Price ?? ln.ProductPrice ?? 0);
                productTotal += ln.Amount ?? 0;
            }
            header.TotalProductPrice = productTotal;
            var discount = header.DiscountPct ?? 0;
            header.TotalPrice = productTotal * (1m - discount / 100m);
            header.Amount = header.TotalPrice;
        }
        var saved = SaveList([header]);
        if (lines == null) return saved;
        var oid = header.Sa_CrmOppOID ?? Guid.Empty;
        if (oid == Guid.Empty) return saved;
        foreach (var ln in lines) ln.OppOID = oid;
        _lines.SaveList(lines);
        return saved;
    }

    public BizSaCrmOppRow? EndOpp(Guid id, int endStatus, string? endRemark)
    {
        var row = LoadRowById(id);
        if (row == null) return null;
        row.EndStatus = endStatus;
        row.EndRemark = endRemark;
        if (endStatus == CrmBizTypes.EndWin) row.DealTime = DateTime.Now;
        SaveList([row]);
        return row;
    }
}
