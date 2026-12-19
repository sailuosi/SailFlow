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

    public List<BizSaCrmDealRow> LoadSelector(string? keyword, int top = 50)
    {
        if (top <= 0 || top > 50) top = 50;
        var kit = Db.useSQL();
        kit.select("mtb.Sa_CrmDealOID, mtb.DealNo, mtb.DealName, mtb.AccountName, mtb.AccountOID, mtb.Amount, mtb.TotalPrice, mtb.DocStatus")
            .from("Sa_CrmDeal as mtb")
            .whereIsOrNull("mtb.SYS_Deleted", 0);
        if (!string.IsNullOrWhiteSpace(keyword))
            kit.whereLikes(["mtb.DealNo", "mtb.DealName", "mtb.AccountName"], keyword.Trim());
        var dt = kit.orderBy("mtb.SYS_Created desc").top(top).query();
        return Db.toList<BizSaCrmDealRow>(dt);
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
        PreserveApprovalFields(header);
        header.DocStatus ??= 0;
        if (string.IsNullOrWhiteSpace(header.DealNo))
            header.DealNo = "D" + DateTime.Now.ToString("yyyyMMddHHmmss");
        if (lines != null)
        {
            decimal productTotal = 0;
            var i = 1;
            foreach (var ln in lines)
            {
                ln.LineNo ??= i++;
                ln.ProductPrice ??= ln.Price;
                if (ln.Amount == null && ln.Count != null && ln.Price != null)
                    ln.Amount = ln.Count * ln.Price * (1m - (ln.DiscountPct ?? 0) / 100m);
                productTotal += ln.Amount ?? 0;
            }
            header.TotalProductPrice = productTotal;
            var discount = header.DiscountPct ?? 0;
            header.TotalPrice = productTotal * (1m - discount / 100m);
            header.Amount = header.TotalPrice;
        }
        var saved = SaveList([header]);
        if (lines == null) return saved;
        var oid = header.Sa_CrmDealOID ?? Guid.Empty;
        if (oid == Guid.Empty) return saved;
        foreach (var ln in lines) ln.HeaderOID = oid;
        _lines.SaveList(lines);
        return saved;
    }

    /// <summary>更新时保留审批/流程字段，避免保存把已发起合同打回草稿。</summary>
    void PreserveApprovalFields(BizSaCrmDealRow header)
    {
        var oid = header.Sa_CrmDealOID ?? Guid.Empty;
        if (oid == Guid.Empty) return;
        var kit = Db.useSQL();
        var dt = kit.select("mtb.*").from("Sa_CrmDeal as mtb")
            .whereGuid("mtb.Sa_CrmDealOID", oid).whereIsOrNull("mtb.SYS_Deleted", 0).query();
        if (dt.Rows.Count == 0) return;
        var existing = Db.toEntity<BizSaCrmDealRow>(dt.Rows[0]);
        header.DocStatus = existing.DocStatus ?? 0;
        header.ProcDefId = existing.ProcDefId;
        header.ProcInstId = existing.ProcInstId;
        header.ProcVer = existing.ProcVer;
        header.FlowNo = existing.FlowNo;
        header.FlowProgress = existing.FlowProgress;
        header.FlowBizState = existing.FlowBizState;
        header.FlowStarted = existing.FlowStarted;
    }
}
