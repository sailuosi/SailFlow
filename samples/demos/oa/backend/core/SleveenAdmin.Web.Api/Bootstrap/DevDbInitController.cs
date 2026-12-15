using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SleveenAdmin.Foundation.Options;

namespace SleveenAdmin.Web.Api.Bootstrap;

/// <summary>Dev-only 应用侧库表初始化。非 Development 返回 404。</summary>
[AllowAnonymous]
[ApiController]
[Route("api/dev/dbinit")]
public sealed class DevDbInitController : ControllerBase
{
    readonly IHostEnvironment _env;
    readonly AppDbInitOrchestrator _orchestrator;
    readonly IOptions<DbInitOptions> _dbInit;
    readonly ILogger<DevDbInitController> _log;

    public DevDbInitController(
        IHostEnvironment env,
        AppDbInitOrchestrator orchestrator,
        IOptions<DbInitOptions> dbInit,
        ILogger<DevDbInitController> log)
    {
        _env = env;
        _orchestrator = orchestrator;
        _dbInit = dbInit;
        _log = log;
    }

    /// <summary>GET /api/dev/dbinit/status — 配置摘要与进程内完成标记。</summary>
    [HttpGet("status")]
    public IActionResult Status()
    {
        if (!_env.IsDevelopment())
            return NotFound();

        var cfg = _dbInit.Value;
        var domains = AppDbInitOrchestrator.AllDomainKeys.ToDictionary(
            key => key,
            key =>
            {
                cfg.Domains.TryGetValue(key, out var d);
                d ??= new DbInitDomainOptions();
                return new
                {
                    enabled = d.Enabled,
                    incremental = d.Incremental,
                    seed = d.Seed,
                    seedUpdate = d.SeedUpdate
                };
            },
            StringComparer.OrdinalIgnoreCase);

        return Ok(new
        {
            environment = _env.EnvironmentName,
            appInitDone = AppDbInitOrchestrator.IsDone,
            domains = AppDbInitOrchestrator.AllDomainKeys,
            dbInit = new
            {
                enabled = cfg.Enabled,
                domains
            }
        });
    }

    /// <summary>
    /// POST /api/dev/dbinit?domains=system,crm&amp;incremental=true&amp;seed=true&amp;seedUpdate=false&amp;force=true
    /// body 可覆盖同名字段。seedUpdate 默认 false（仅插入缺失种子行）。
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Run(
        [FromQuery] string? domains,
        [FromQuery] bool? incremental,
        [FromQuery] bool? seed,
        [FromQuery] bool? seedUpdate,
        [FromQuery] bool force = true,
        [FromBody] DbInitRunRequest? body = null,
        CancellationToken cancellationToken = default)
    {
        if (!_env.IsDevelopment())
            return NotFound();

        var req = body ?? new DbInitRunRequest();
        if (req.Domains is null or { Length: 0 } && !string.IsNullOrWhiteSpace(domains))
        {
            req.Domains = domains.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        req.Incremental ??= incremental;
        req.Seed ??= seed;
        req.SeedUpdate ??= seedUpdate;
        if (force)
            req.Force = true;

        _log.LogWarning(
            "Dev DbInit requested: domains={Domains}, incremental={Incremental}, seed={Seed}, seedUpdate={SeedUpdate}, force={Force}",
            req.Domains is null ? "(config)" : string.Join(',', req.Domains),
            req.Incremental, req.Seed, req.SeedUpdate, req.Force);

        try
        {
            var result = await _orchestrator.RunAsync(req, cancellationToken).ConfigureAwait(false);
            return Ok(new
            {
                ok = true,
                skipped = result.Skipped,
                reason = result.Reason,
                domains = result.Domains,
                logs = result.Logs
            });
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Dev DbInit failed.");
            return StatusCode(500, new { ok = false, error = ex.Message });
        }
    }
}
