using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Crm.Service;
public sealed class BizSaCrmDealLineService : BizServiceBase<BizSaCrmDealLineRow>
{
    public override string BizName => "Biz_Sa_CrmDealLine";
    protected override string TableName => "Sa_CrmDealLine";
    protected override string OidColumn => "Sa_CrmDealLineOID";
    protected override string DefaultOrderBy => "mtb.LineNo";
}
