using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpSoutLineService : BizServiceBase<BizSaErpSoutLineRow>
{
    public override string BizName => "Biz_Sa_ErpSoutLine";
    protected override string TableName => "Sa_ErpSoutLine";
    protected override string OidColumn => "Sa_ErpSoutLineOID";
    protected override string DefaultOrderBy => "mtb.LineNo";
}
