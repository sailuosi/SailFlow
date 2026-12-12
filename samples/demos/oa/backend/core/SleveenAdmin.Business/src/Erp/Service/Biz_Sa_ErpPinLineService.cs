using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpPinLineService : BizServiceBase<BizSaErpPinLineRow>
{
    public override string BizName => "Biz_Sa_ErpPinLine";
    protected override string TableName => "Sa_ErpPinLine";
    protected override string OidColumn => "Sa_ErpPinLineOID";
    protected override string DefaultOrderBy => "mtb.LineNo";
}
