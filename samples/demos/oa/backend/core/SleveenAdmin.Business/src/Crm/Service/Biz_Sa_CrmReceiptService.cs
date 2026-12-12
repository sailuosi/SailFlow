using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmReceiptService : BizServiceBase<BizSaCrmReceiptRow>
{
    public override string BizName => "Biz_Sa_CrmReceipt";
    protected override string TableName => "Sa_CrmReceipt";
    protected override string OidColumn => "Sa_CrmReceiptOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.ReceiptNo", "mtb.DealName", "mtb.AccountName"], input.Keyword.Trim());
    }
    public override BizAffectedResult SaveList(IReadOnlyList<BizSaCrmReceiptRow> rows)
    {
        foreach (var r in rows)
        {
            if (r == null) continue;
            r.DocStatus ??= 0;
            if (string.IsNullOrWhiteSpace(r.ReceiptNo))
                r.ReceiptNo = "R" + DateTime.Now.ToString("yyyyMMddHHmmss");
        }
        return base.SaveList(rows);
    }
}
