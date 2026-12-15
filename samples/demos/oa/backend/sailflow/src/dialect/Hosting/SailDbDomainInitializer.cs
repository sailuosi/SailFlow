using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using mooSQL.data;
using sailflow.AI.Runtime;
using sailflow.hosting;
using sailflow.service;
using SleveenAdmin.Foundation.Bootstrap;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Foundation.Options;
using SleveenAdmin.Sailflow.Biz.Hosting;
using SleveenAdmin.Sailflow.UnitScope;

namespace SleveenAdmin.Sailflow.Hosting;

/// <summary>sail 域：流程宿主表；连接来自 <see cref="SailClient"/>。</summary>
[Scoped]
public sealed class SailDbDomainInitializer(
    SailClient client,
    IHostEnvironment env,
    IWorkflowService wf,
    IOptions<OaBizHostOptions> bizOpts,
    ILogger<SailDbDomainInitializer> log) : DbDomainInitializerBase
{
    public override string Key => "sail";

    public override SQLBuilder CreateSqlBuilder() => client.UseRunSQL();

    protected override DBTableCreator ConfigureCreator(DBTableCreator wk)
        => SailHostSchemaInitializer.UseSailColumnTypes(wk, CreateSqlBuilder());

    protected override void CreateTables(DBTableCreator wk, DbInitDomainOptions options)
        => SailHostSchemaInitializer.AppendAllTables(wk, includeAi: true);

    protected override void AfterCreateTables(SQLBuilder kit, DbInitDomainOptions options)
    {
        SailHostSchemaInitializer.EnsureAllIndexes(kit);
        SailProcessAuthStore.ApplyForDbInit();
        AiRuntime.UseDefaultExecutor(client);
        SailCash.MarkSchemaDone();
    }

    protected override string SeedData(SQLBuilder kit, DbInitDomainOptions options)
    {
        var n = SailProductSeed.EnsureAll(kit);
        log.LogInformation("Sail DbInit seeded={Seeded}", n);

        try
        {
            SailFixtureSeed.ImportForced(env, wf, bizOpts.Value, log);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "SailFixtureSeed ImportForced failed during sail domain seed.");
        }

        return $"SailHostSchema: seeded={n}; fixtures attempted";
    }
}
