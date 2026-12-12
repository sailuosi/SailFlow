using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpXoutLineService : BizServiceBase<BizSaErpXoutLineRow>
{
    public override string BizName => "Biz_Sa_ErpXoutLine";
    protected override string TableName => "Sa_ErpXoutLine";
    protected override string OidColumn => "Sa_ErpXoutLineOID";
    protected override string DefaultOrderBy => "mtb.LineNo";
}
