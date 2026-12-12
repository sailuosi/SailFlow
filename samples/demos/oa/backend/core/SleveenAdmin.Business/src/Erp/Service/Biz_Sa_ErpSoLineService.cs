using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpSoLineService : BizServiceBase<BizSaErpSoLineRow>
{
    public override string BizName => "Biz_Sa_ErpSoLine";
    protected override string TableName => "Sa_ErpSoLine";
    protected override string OidColumn => "Sa_ErpSoLineOID";
    protected override string DefaultOrderBy => "mtb.LineNo";
}
