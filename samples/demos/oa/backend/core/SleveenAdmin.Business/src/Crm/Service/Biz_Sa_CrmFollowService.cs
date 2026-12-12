using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmFollowService : BizServiceBase<BizSaCrmFollowRow>
{
    public override string BizName => "Biz_Sa_CrmFollow";
    protected override string TableName => "Sa_CrmFollow";
    protected override string OidColumn => "Sa_CrmFollowOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
    protected override void ApplyKeyword(SQLBuilder kit, BizQueryInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Keyword)) return;
        kit.whereLikes(["mtb.Content", "mtb.BizKind", "mtb.OwnerName"], input.Keyword.Trim());
    }


}
