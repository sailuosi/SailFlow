using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpCollectLineService : BizServiceBase<BizSaErpCollectLineRow>
{
    public override string BizName => "Biz_Sa_ErpCollectLine";
    protected override string TableName => "Sa_ErpCollectLine";
    protected override string OidColumn => "Sa_ErpCollectLineOID";
    protected override string DefaultOrderBy => "mtb.LineNo";
}
