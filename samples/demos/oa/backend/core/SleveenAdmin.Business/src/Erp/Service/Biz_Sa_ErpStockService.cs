using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Erp.Service;
public sealed class BizSaErpStockService : BizServiceBase<BizSaErpStockRow>
{
    public override string BizName => "Biz_Sa_ErpStock";
    protected override string TableName => "Sa_ErpStock";
    protected override string OidColumn => "Sa_ErpStockOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
}
