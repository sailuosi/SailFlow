using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpMoveLineService : BizServiceBase<BizSaErpMoveLineRow>
{
    public override string BizName => "Biz_Sa_ErpMoveLine";
    protected override string TableName => "Sa_ErpMoveLine";
    protected override string OidColumn => "Sa_ErpMoveLineOID";
    protected override string DefaultOrderBy => "mtb.LineNo";
}
