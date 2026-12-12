using mooSQL.data;
using SleveenAdmin.Foundation.Biz;
namespace SleveenAdmin.Business.Erp.Service;
public sealed class BizSaErpStockRecordService : BizServiceBase<BizSaErpStockRecordRow>
{
    public override string BizName => "Biz_Sa_ErpStockRecord";
    protected override string TableName => "Sa_ErpStockRecord";
    protected override string OidColumn => "Sa_ErpStockRecordOID";
    protected override string DefaultOrderBy => "mtb.SYS_Created desc";
}
