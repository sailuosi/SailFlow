using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpXinLineService : BizServiceBase<BizSaErpXinLineRow>
{
    public override string BizName => "Biz_Sa_ErpXinLine";
    protected override string TableName => "Sa_ErpXinLine";
    protected override string OidColumn => "Sa_ErpXinLineOID";
    protected override string DefaultOrderBy => "mtb.LineNo";
}
