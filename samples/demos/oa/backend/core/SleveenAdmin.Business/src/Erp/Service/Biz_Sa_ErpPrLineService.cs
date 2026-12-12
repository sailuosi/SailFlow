using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpPrLineService : BizServiceBase<BizSaErpPrLineRow>
{
    public override string BizName => "Biz_Sa_ErpPrLine";
    protected override string TableName => "Sa_ErpPrLine";
    protected override string OidColumn => "Sa_ErpPrLineOID";
    protected override string DefaultOrderBy => "mtb.LineNo";
}
