using mooSQL.data;
using SleveenAdmin.Business.Crm.DBLayer;
using SleveenAdmin.Foundation.Bootstrap;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Foundation.Options;

namespace SleveenAdmin.Business.Crm;

[Scoped]
public sealed class CrmDbInitializer(DBInsCash cash) : IDbDomainInitializer
{
    public string Key => "crm";

    static readonly Type[] EntityTypes =
    [
        typeof(Sa_CrmLead), typeof(Sa_CrmAccount), typeof(Sa_CrmContact),
        typeof(Sa_CrmOpp), typeof(Sa_CrmOppStage), typeof(Sa_CrmOppStatusType), typeof(Sa_CrmOppLine),
        typeof(Sa_CrmContactOpp), typeof(Sa_CrmSku), typeof(Sa_CrmSkuCategory), typeof(Sa_CrmFollow),
        typeof(Sa_CrmReceiptPlan), typeof(Sa_CrmDeal), typeof(Sa_CrmDealLine), typeof(Sa_CrmReceipt),
        typeof(Sa_CrmPermission), typeof(Sa_CrmPoolConfig), typeof(Sa_CrmLimitConfig), typeof(Sa_CrmDealConfig),
    ];

    public Task<string> InitializeAsync(DbInitDomainOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        cancellationToken.ThrowIfCancellationRequested();
        if (!options.Enabled)
            return Task.FromResult("crm: skipped (disabled)");

        var db = cash.getInstance(MooSqlSetup.DefaultPosition);
        DbTableInit.EnsureEntities(db, EntityTypes, options.Incremental);
        return Task.FromResult($"crm: tables ensured (incremental={options.Incremental})");
    }
}
