using System.Text;
using mooSQL.data;
using SleveenAdmin.Foundation.Options;

namespace SleveenAdmin.Foundation.Bootstrap;

/// <summary>
/// 分域库表初始化基类：按 <see cref="DbInitDomainOptions"/> 选择 upsert/auto，并门控种子。
/// 连接位由子类 <see cref="CreateSqlBuilder"/> 指定，基类不写死。
/// </summary>
public abstract class DbDomainInitializerBase : IDbDomainInitializer
{
    public abstract string Key { get; }

    /// <summary>子类指定本域使用的 SQL 连接。</summary>
    public abstract SQLBuilder CreateSqlBuilder();

    /// <summary>
    /// 默认模板：Incremental→upsert/auto → CreateTables →（可选）SeedData。
    /// 异步宿主域可整段重写本方法。
    /// </summary>
    public virtual Task<string> InitializeAsync(DbInitDomainOptions options, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        options ??= new DbInitDomainOptions();

        var kit = CreateSqlBuilder();
        var wk = kit.useDBInit();
        if (options.Incremental)
            wk.upsertMode();
        else
            wk.autoMode();
        wk = ConfigureCreator(wk);

        CreateTables(wk, options);
        AfterCreateTables(kit, options);

        var log = new StringBuilder();
        log.Append(wk.WorkingProgress);
        if (options.Seed)
        {
            var seedLog = SeedData(kit, options);
            if (!string.IsNullOrWhiteSpace(seedLog))
            {
                log.AppendLine();
                log.Append(seedLog);
            }
        }

        return Task.FromResult(log.ToString());
    }

    /// <summary>在 mode 设定后、建表前调整 creator（如 sail 的 columnTypeByTag）。</summary>
    protected virtual DBTableCreator ConfigureCreator(DBTableCreator wk) => wk;

    /// <summary>挂本域 <c>createTable&lt;T&gt;()</c> 链。</summary>
    protected abstract void CreateTables(DBTableCreator wk, DbInitDomainOptions options);

    /// <summary>建表后附属步骤（索引、旁路 Ensure 收编等）。</summary>
    protected virtual void AfterCreateTables(SQLBuilder kit, DbInitDomainOptions options)
    {
    }

    /// <summary>写种子；无种子域保持默认空串。受 <see cref="DbInitDomainOptions.Seed"/> 门控。</summary>
    protected virtual string SeedData(SQLBuilder kit, DbInitDomainOptions options) => string.Empty;
}
