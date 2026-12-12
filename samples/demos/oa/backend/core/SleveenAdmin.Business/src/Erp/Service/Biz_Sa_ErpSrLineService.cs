using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpSrLineService : BizServiceBase<BizSaErpSrLineRow>
{
    public override string BizName => "Biz_Sa_ErpSrLine";
    protected override string TableName => "Sa_ErpSrLine";
    protected override string OidColumn => "Sa_ErpSrLineOID";
    protected override string DefaultOrderBy => "mtb.LineNo";
}
