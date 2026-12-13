using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpPayService : BizServiceBase<BizSaErpPayRow>
{
    readonly BizSaErpPayLineService _lines;

    public BizSaErpPayService(BizSaErpPayLineService lines) => _lines = lines;

    public override string BizName => "Biz_Sa_ErpPay";
    protected override string TableName => "Sa_ErpPay";
    protected override string OidColumn => "Sa_ErpPayOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";

    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.BillNo", "mtb.Title", "mtb.PartnerName"], input.Keyword.Trim());
    }

    public List<BizSaErpPayLineRow> LoadLines(Guid headerId)
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.*").from("Sa_ErpPayLine as mtb")
            .where("mtb.HeaderOID", headerId)
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .orderBy("mtb.LineNo")
            .query();
        return Db.toList<BizSaErpPayLineRow>(dt);
    }

    public BizAffectedResult SaveFull(BizSaErpPayRow header, List<BizSaErpPayLineRow>? lines)
    {
        ArgumentNullException.ThrowIfNull(header);
        header.DocStatus ??= 0;
        if (string.IsNullOrWhiteSpace(header.BillNo))
            header.BillNo = "PAY" + DateTime.Now.ToString("yyyyMMddHHmmss");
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
        var oid = header.Sa_ErpPayOID;
        if (oid == Guid.Empty) return saved;
        foreach (var ln in lines) ln.HeaderOID = oid;
        _lines.SaveList(lines);
        return saved;
    }

}

