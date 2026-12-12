using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmReceiptPlanService : BizServiceBase<BizSaCrmReceiptPlanRow>
{
    public override string BizName => "Biz_Sa_CrmReceiptPlan";
    protected override string TableName => "Sa_CrmReceiptPlan";
    protected override string OidColumn => "Sa_CrmReceiptPlanOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.DealName", "mtb.Remark"], input.Keyword.Trim());
    }


}
