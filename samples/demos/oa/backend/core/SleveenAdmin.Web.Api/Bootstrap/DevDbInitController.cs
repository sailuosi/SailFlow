using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
    readonly ILogger<DevDbInitController> _log;

    public DevDbInitController(
        IHostEnvironment env,
        AppDbInitOrchestrator orchestrator,
        ILogger<DevDbInitController> log)
    {
        _env = env;
        _orchestrator = orchestrator;
        _log = log;
    }

    /// <summary>
    /// POST /api/dev/dbinit?domains=system,crm&amp;incremental=true&amp;seed=false&amp;force=true
    /// body 可覆盖同名字段。
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Run(
        [FromQuery] string? domains,
        [FromQuery] bool? incremental,
        [FromQuery] bool? seed,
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
        if (force)
            req.Force = true;

        _log.LogWarning(
            "Dev DbInit requested: domains={Domains}, incremental={Incremental}, seed={Seed}, force={Force}",
            req.Domains is null ? "(config)" : string.Join(',', req.Domains),
            req.Incremental, req.Seed, req.Force);

        try
        {
            var result = await _orchestrator.RunAsync(req, cancellationToken).ConfigureAwait(false);
            return Ok(new
            {
                ok = true,
                skipped = result.Skipped,
                reason = result.Reason,
                domains = result.Domains
            });
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Dev DbInit failed.");
            return StatusCode(500, new { ok = false, error = ex.Message });
        }
    }
}
