using mooSQL.data;
using mooSQL.data.model;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;

namespace SleveenAdmin.System.Bootstrap.Service;

[Scoped]
public sealed class HealthService
{
    private readonly DBInsCash _cash;

    public HealthService(DBInsCash cash) => _cash = cash;

    public Task<(bool DbConnected, string Message)> CheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var db = _cash.getInstance(MooSqlSetup.DefaultPosition);
            var executor = new DBExecutor(db);
            executor.ExeQueryScalar<int>(new SQLCmd(db.dialect.sentence.getPingSQL(), new Paras()));
            return Task.FromResult((true, "database connected"));
        }
        catch (Exception ex)
        {
            return Task.FromResult((false, ex.Message));
        }
    }
}
