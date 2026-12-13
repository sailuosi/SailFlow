using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Foundation.Models;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpSoService : BizServiceBase<BizSaErpSoRow>
{
    readonly BizSaErpSoLineService _lines;

    public BizSaErpSoService(BizSaErpSoLineService lines) => _lines = lines;

    public override string BizName => "Biz_Sa_ErpSo";
    protected override string TableName => "Sa_ErpSo";
    protected override string OidColumn => "Sa_ErpSoOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";

    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.BillNo", "mtb.Title", "mtb.PartnerName"], input.Keyword.Trim());
    }

    public List<BizSaErpSoLineRow> LoadLines(Guid headerId)
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.*").from("Sa_ErpSoLine as mtb")
            .where("mtb.HeaderOID", headerId)
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .orderBy("mtb.LineNo")
            .query();
        return Db.toList<BizSaErpSoLineRow>(dt);
    }

    public BizAffectedResult SaveFull(BizSaErpSoRow header, List<BizSaErpSoLineRow>? lines)
    {
        ArgumentNullException.ThrowIfNull(header);
        header.DocStatus ??= 0;
        if (string.IsNullOrWhiteSpace(header.BillNo))
            header.BillNo = "SO" + DateTime.Now.ToString("yyyyMMddHHmmss");

        if (lines != null)
        {
            foreach (var ln in lines)
            {
                ErpBillCalc.ApplyLine(ln.Count, ln.Price, ln.TaxPercent, out var amt, out var tax);
                ln.Amount = amt;
                ln.TaxPrice = tax;
                ln.ProductPrice ??= ln.Price;
            }
            ErpBillCalc.SummarizeHeader(
                lines.Select(ln => (ln.Amount ?? 0m, ln.TaxPrice ?? 0m, ln.Count ?? 0m)),
                header.DiscountPercent, header.DiscountPrice,
                out var tc, out var tpp, out var ttp, out var disc, out var amount);
            header.TotalCount = tc;
            header.TotalProductPrice = tpp;
            header.TotalTaxPrice = ttp;
            header.DiscountPrice = disc;
            header.Amount = amount;
        }

        var saved = SaveList([header]);
        if (lines == null) return saved;
        var oid = header.Sa_ErpSoOID;
        if (oid == Guid.Empty) return saved;
        foreach (var ln in lines) ln.HeaderOID = oid;
        _lines.SaveList(lines);
        return saved;
    }

    public PagedResult<BizSaErpSoLineRow> EnableOut(BizQueryInput input)
        => EnableWhere(input, "ifnull(mtb.OutCount,0) < ifnull(mtb.Count,0)");

    public PagedResult<BizSaErpSoLineRow> EnableReturn(BizQueryInput input)
        => EnableWhere(input, "ifnull(mtb.ReturnCount,0) < ifnull(mtb.OutCount,0)");

    PagedResult<BizSaErpSoLineRow> EnableWhere(BizQueryInput input, string remainSql)
    {
        var page = input.ResolvePage();
        var size = input.ResolvePageSize();
        var kit = Db.useSQL();
        kit.select("mtb.*")
            .from("Sa_ErpSoLine as mtb")
            .join("Sa_ErpSo as h on h.Sa_ErpSoOID = mtb.HeaderOID")
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .whereIsOrNull("h.SYS_Deleted", 0)
            .where("h.DocStatus", 20)
            .where(remainSql);
        if (!string.IsNullOrWhiteSpace(input.Keyword))
            kit.whereLikes(["mtb.ProductCode", "mtb.ProductName", "h.BillNo"], input.Keyword.Trim());
        var total = kit.count();
        var dt = kit.setPage(size, page).orderBy("mtb.LineNo").query();
        return PagedResult<BizSaErpSoLineRow>.Create(Db.toList<BizSaErpSoLineRow>(dt), page, size, total);
    }
}
