using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using sailflow.hosting;
using sailflow.service;
using SleveenAdmin.Sailflow.Biz.Hosting;
using SleveenAdmin.Sailflow.Hosting;

namespace SleveenAdmin.Sailflow.Controller;

/// <summary>探活 / InitDb；路由 api/sail/Probe。Ping 匿名；init-db 仅 Development。</summary>
[AllowAnonymous]
[Route("api/sail/[controller]")]
[ApiController]
public class ProbeController : ControllerBase
{
    private readonly SailClient _client;
    private readonly IHostEnvironment _env;
    private readonly IWorkflowService _wf;
    private readonly OaBizHostOptions _bizOpts;

    public ProbeController(
        SailClient client,
        IHostEnvironment env,
        IWorkflowService wf,
        IOptions<OaBizHostOptions> bizOpts)
    {
        _client = client;
        _env = env;
        _wf = wf;
        _bizOpts = bizOpts.Value;
    }

    [HttpGet("ping")]
    public IActionResult Ping()
    {
        try
        {
            var db = _client.GetDB();
            var table = db.ExeQuery("select 1 as n");
            var one = table.Rows.Count > 0 ? Convert.ToInt32(table.Rows[0][0]) : -1;
            return Ok(new
            {
                ok = true,
                scalar = one,
                position = SailflowDefaults.DbPosition,
                dialect = db.dialect?.GetType().Name,
                dbName = db.config?.name
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { ok = false, error = ex.Message });
        }
    }

    /// <summary>
    /// POST api/sail/Probe/init-db?seed=true — 流程库建表（仅 Development）。
    /// 日常请优先用 /dev/dbinit.html 的 sail 域卡片。
    /// </summary>
    [HttpPost("init-db")]
    public IActionResult InitDb([FromQuery] bool seed = true)
    {
        if (!_env.IsDevelopment())
            return NotFound();

        try
        {
            var result = SailHostSchemaInitializer.InitDb(_client, seed);
            SailCash.MarkSchemaDone();
            if (seed)
                SailFixtureSeed.ImportForced(_env, _wf, _bizOpts);

            return Ok(new
            {
                ok = true,
                seededRows = result.SeededRows,
                progress = result.Progress,
                position = SailflowDefaults.DbPosition,
                schemaDone = SailCash.IsSchemaDone,
                fixtures = seed
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { ok = false, error = ex.Message });
        }
    }
}
