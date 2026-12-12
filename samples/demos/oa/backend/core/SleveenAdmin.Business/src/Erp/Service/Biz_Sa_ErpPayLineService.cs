using mooSQL.data;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Service;

public sealed class BizSaErpPayLineService : BizServiceBase<BizSaErpPayLineRow>
{
    public override string BizName => "Biz_Sa_ErpPayLine";
    protected override string TableName => "Sa_ErpPayLine";
    protected override string OidColumn => "Sa_ErpPayLineOID";
    protected override string DefaultOrderBy => "mtb.LineNo";
}
