using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpXoutService : BizServiceBase<BizSaErpXoutRow>
{
    readonly BizSaErpXoutLineService _lines;

    public BizSaErpXoutService(BizSaErpXoutLineService lines) => _lines = lines;

    public override string BizName => "Biz_Sa_ErpXout";
    protected override string TableName => "Sa_ErpXout";
    protected override string OidColumn => "Sa_ErpXoutOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";

    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.BillNo", "mtb.Title", "mtb.PartnerName"], input.Keyword.Trim());
    }

    public List<BizSaErpXoutLineRow> LoadLines(Guid headerId)
    {
        var kit = Db.useSQL();
        var dt = kit.select("mtb.*").from("Sa_ErpXoutLine as mtb")
            .where("mtb.HeaderOID", headerId)
            .whereIsOrNull("mtb.SYS_Deleted", 0)
            .orderBy("mtb.LineNo")
            .query();
        return Db.toList<BizSaErpXoutLineRow>(dt);
    }

    public BizAffectedResult SaveFull(BizSaErpXoutRow header, List<BizSaErpXoutLineRow>? lines)
    {
        ArgumentNullException.ThrowIfNull(header);
        header.DocStatus ??= 0;
        if (string.IsNullOrWhiteSpace(header.BillNo))
            header.BillNo = "XOUT" + DateTime.Now.ToString("yyyyMMddHHmmss");
        var saved = SaveList([header]);
        if (lines == null) return saved;
        var oid = header.Sa_ErpXoutOID;
        if (oid == Guid.Empty) return saved;
        foreach (var ln in lines)
        {
            ln.HeaderOID = oid;
            if (ln.Amount == null && ln.Count != null && ln.Price != null)
                ln.Amount = ln.Count * ln.Price;
        }
        _lines.SaveList(lines);
        return saved;
    }

}
