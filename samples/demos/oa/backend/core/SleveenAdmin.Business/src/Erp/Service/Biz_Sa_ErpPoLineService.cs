using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpPoLineService : BizServiceBase<BizSaErpPoLineRow>
{
    public override string BizName => "Biz_Sa_ErpPoLine";
    protected override string TableName => "Sa_ErpPoLine";
    protected override string OidColumn => "Sa_ErpPoLineOID";
    protected override string DefaultOrderBy => "mtb.LineNo";
}
