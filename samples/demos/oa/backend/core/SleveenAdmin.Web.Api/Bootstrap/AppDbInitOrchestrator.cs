using Microsoft.Extensions.Options;
using SleveenAdmin.Business.Crm;
using SleveenAdmin.Business.Erp;
using SleveenAdmin.Business.Portal;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Foundation.Options;
using SleveenAdmin.Oa.Hosting;
using SleveenAdmin.Officeman.Ebook;
using SleveenAdmin.System.Bootstrap;

namespace SleveenAdmin.Web.Api.Bootstrap;

/// <summary>应用侧库表唯一编排入口（system/portal/ebook/erp/crm/oa）。流程库不在此。</summary>
[Scoped]
public sealed class AppDbInitOrchestrator
{
    public static readonly string[] AllDomainKeys =
        ["system", "portal", "ebook", "erp", "crm", "oa"];

    static readonly object Gate = new();
    static bool _done;

    readonly IOptions<DbInitOptions> _options;
    readonly IDbInitializer _system;
    readonly PortalDbInitializer _portal;
    readonly EbookDbInitializer _ebook;
    readonly ErpDbInitializer _erp;
    readonly CrmDbInitializer _crm;
    readonly OaDbInitializer _oa;
    readonly ILogger<AppDbInitOrchestrator> _log;

    public AppDbInitOrchestrator(
        IOptions<DbInitOptions> options,
        IDbInitializer system,
        PortalDbInitializer portal,
        EbookDbInitializer ebook,
        ErpDbInitializer erp,
        CrmDbInitializer crm,
        OaDbInitializer oa,
        ILogger<AppDbInitOrchestrator> log)
    {
        _options = options;
        _system = system;
        _portal = portal;
        _ebook = ebook;
        _erp = erp;
        _crm = crm;
        _oa = oa;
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
            _log.LogInformation("DbInit.Enabled=false；跳过应用侧自动建表。");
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

            await RunDomainAsync(key, effective, cancellationToken).ConfigureAwait(false);
            ran.Add(key);
        }

        lock (Gate)
            _done = true;

        return new AppDbInitResult { Domains = ran.ToArray() };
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

    Task RunDomainAsync(string key, DbInitDomainOptions options, CancellationToken ct) =>
        key.ToLowerInvariant() switch
        {
            "system" => _system.InitializeAsync(options, ct),
            "portal" => _portal.InitializeAsync(options, ct),
            "ebook" => _ebook.InitializeAsync(options, ct),
            "erp" => _erp.InitializeAsync(options, ct),
            "crm" => _crm.InitializeAsync(options, ct),
            "oa" => _oa.InitializeAsync(options, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown DbInit domain.")
        };
}

public sealed class AppDbInitResult
{
    public bool Skipped { get; set; }
    public string? Reason { get; set; }
    public string[] Domains { get; set; } = [];
}
