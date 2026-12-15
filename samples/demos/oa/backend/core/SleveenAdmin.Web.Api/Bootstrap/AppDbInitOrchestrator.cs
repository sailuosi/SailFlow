using Microsoft.Extensions.Options;
using SleveenAdmin.Foundation.Bootstrap;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Foundation.Options;

namespace SleveenAdmin.Web.Api.Bootstrap;

/// <summary>库表唯一编排入口（system/portal/ebook/erp/crm/oa/sail）。</summary>
[Scoped]
public sealed class AppDbInitOrchestrator
{
    public static readonly string[] AllDomainKeys =
        ["system", "portal", "ebook", "erp", "crm", "oa", "sail"];

    static readonly object Gate = new();
    static bool _done;

    readonly IOptions<DbInitOptions> _options;
    readonly Dictionary<string, IDbDomainInitializer> _initializers;
    readonly ILogger<AppDbInitOrchestrator> _log;

    public AppDbInitOrchestrator(
        IOptions<DbInitOptions> options,
        IEnumerable<IDbDomainInitializer> initializers,
        ILogger<AppDbInitOrchestrator> log)
    {
        _options = options;
        _initializers = initializers.ToDictionary(i => i.Key, i => i, StringComparer.OrdinalIgnoreCase);
        _log = log;
    }

    public static bool IsDone => _done;

    /// <summary>
    /// 启动自动入口：仅当 <see cref="DbInitOptions.Enabled"/> 为 true 时执行；进程内成功一次后跳过。
    /// </summary>
    public Task<AppDbInitResult> RunAutoAsync(CancellationToken cancellationToken = default)
    {
        var cfg = _options.Value;
        if (!cfg.Enabled)
        {
            _log.LogInformation("DbInit.Enabled=false；跳过自动建表。");
            return Task.FromResult(new AppDbInitResult { Skipped = true, Reason = "DbInit.Enabled=false" });
        }

        return RunAsync(new DbInitRunRequest(), cancellationToken);
    }

    /// <summary>手动/强制入口：不受 DbInit.Enabled 限制；Force=true 可重复执行。</summary>
    public async Task<AppDbInitResult> RunAsync(DbInitRunRequest? request, CancellationToken cancellationToken = default)
    {
        request ??= new DbInitRunRequest();
        if (!request.Force && _done)
        {
            return new AppDbInitResult { Skipped = true, Reason = "already-done" };
        }

        var cfg = _options.Value;
        var wanted = ResolveDomainKeys(request.Domains, cfg);
        var ran = new List<string>();
        var logs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var key in wanted)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!cfg.Domains.TryGetValue(key, out var domainCfg))
                domainCfg = DefaultDomain(key);

            var effective = new DbInitDomainOptions
            {
                Enabled = domainCfg.Enabled,
                Incremental = request.Incremental ?? domainCfg.Incremental,
                Seed = request.Seed ?? domainCfg.Seed,
                SeedUpdate = request.SeedUpdate ?? domainCfg.SeedUpdate
            };

            // 手动指定域列表时，即使配置 Enabled=false 也执行（显式点名）
            if (request.Domains is { Length: > 0 })
                effective.Enabled = true;

            if (!effective.Enabled)
            {
                _log.LogInformation("DbInit domain {Domain} disabled；跳过。", key);
                continue;
            }

            _log.LogInformation(
                "DbInit domain {Domain}: incremental={Incremental}, seed={Seed}, seedUpdate={SeedUpdate}",
                key, effective.Incremental, effective.Seed, effective.SeedUpdate);

            var domainLog = await RunDomainAsync(key, effective, cancellationToken).ConfigureAwait(false);
            logs[key] = domainLog ?? string.Empty;
            ran.Add(key);
        }

        lock (Gate)
            _done = true;

        return new AppDbInitResult { Domains = ran.ToArray(), Logs = logs };
    }

    static string[] ResolveDomainKeys(string[]? requested, DbInitOptions cfg)
    {
        if (requested is { Length: > 0 })
        {
            return requested
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        return AllDomainKeys
            .Where(k => !cfg.Domains.TryGetValue(k, out var d) || d.Enabled)
            .ToArray();
    }

    static DbInitDomainOptions DefaultDomain(string key) => key.ToLowerInvariant() switch
    {
        "system" or "portal" or "ebook" => new DbInitDomainOptions { Enabled = true, Incremental = true, Seed = true },
        _ => new DbInitDomainOptions { Enabled = true, Incremental = true, Seed = false }
    };

    async Task<string> RunDomainAsync(string key, DbInitDomainOptions options, CancellationToken ct)
    {
        if (!_initializers.TryGetValue(key, out var init))
            throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown DbInit domain.");

        return await init.InitializeAsync(options, ct).ConfigureAwait(false);
    }
}

public sealed class AppDbInitResult
{
    public bool Skipped { get; set; }
    public string? Reason { get; set; }
    public string[] Domains { get; set; } = [];
    public Dictionary<string, string> Logs { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
