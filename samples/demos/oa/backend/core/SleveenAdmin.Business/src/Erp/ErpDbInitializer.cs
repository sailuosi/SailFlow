using mooSQL.data;
using mooSQL.data.model;
using SleveenAdmin.Business.Erp.DBLayer;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.Business.Erp;

[Scoped]
public sealed class ErpDbInitializer(DBInsCash cash)
{
    static readonly Type[] EntityTypes =
    [
        typeof(Sa_ErpCategory), typeof(Sa_ErpUnit), typeof(Sa_ErpProduct),
        typeof(Sa_ErpVendor), typeof(Sa_ErpCustomer), typeof(Sa_ErpWarehouse), typeof(Sa_ErpAccount),
        typeof(Sa_ErpPo), typeof(Sa_ErpPoLine),
        typeof(Sa_ErpPin), typeof(Sa_ErpPinLine),
        typeof(Sa_ErpPr), typeof(Sa_ErpPrLine),
        typeof(Sa_ErpSo), typeof(Sa_ErpSoLine),
        typeof(Sa_ErpSout), typeof(Sa_ErpSoutLine),
        typeof(Sa_ErpSr), typeof(Sa_ErpSrLine),
        typeof(Sa_ErpXin), typeof(Sa_ErpXinLine),
        typeof(Sa_ErpXout), typeof(Sa_ErpXoutLine),
        typeof(Sa_ErpMove), typeof(Sa_ErpMoveLine),
        typeof(Sa_ErpCheck), typeof(Sa_ErpCheckLine),
        typeof(Sa_ErpPay), typeof(Sa_ErpPayLine),
        typeof(Sa_ErpCollect), typeof(Sa_ErpCollectLine),
        typeof(Sa_ErpStock), typeof(Sa_ErpStockRecord),
    ];

    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var db = cash.getInstance(MooSqlSetup.DefaultPosition);
        db.useDDL().doInitTable(new DMLOption(), EntityTypes);
        return Task.CompletedTask;
    }
}
