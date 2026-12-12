using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpCheckLineService : BizServiceBase<BizSaErpCheckLineRow>
{
    public override string BizName => "Biz_Sa_ErpCheckLine";
    protected override string TableName => "Sa_ErpCheckLine";
    protected override string OidColumn => "Sa_ErpCheckLineOID";
    protected override string DefaultOrderBy => "mtb.LineNo";
}
