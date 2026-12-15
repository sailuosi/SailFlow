using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using sailflow.hosting;
using sailflow.service;
using SleveenAdmin.Sailflow.Hosting;

namespace SleveenAdmin.Sailflow.Biz.Hosting;

/// <summary>
/// 流程侧种子附属：在 <c>Sail:Host:Seed=true</c> 时导入 OA 业务 BPMN（timeoff/crm/erp）。
/// 仅应由 sail 域 Seed / Probe init-db / Host.Seed 触发，禁止业务请求路径调用。
/// </summary>
public static class SailFixtureSeed
{
    public static void TryImport(
        IServiceProvider sp,
        IHostEnvironment env,
        ILogger? log = null)
    {
        var hostOpts = sp.GetService<IOptions<SailHostOptions>>();
        if (hostOpts?.Value is not { Enabled: true, Seed: true })
            return;

        // 触发 SailCash.EnsureSchemaOnce（若尚未建表）
        _ = sp.GetService<SailClient>();

        var wf = sp.GetService<IWorkflowService>();
        var bizOpts = sp.GetService<IOptions<OaBizHostOptions>>();
        if (wf is null || bizOpts?.Value is null)
        {
            log?.LogWarning("SailFixtureSeed skipped: IWorkflowService or OaBiz options missing.");
            return;
        }

        try
        {
            FixtureBootstrap.ImportAll(env, wf, bizOpts.Value, log);
        }
        catch (Exception ex)
        {
            log?.LogWarning(ex, "SailFixtureSeed ImportAll failed.");
        }
    }

    /// <summary>Probe 手动 seed 路径：忽略 Host.Seed 开关，强制导入 fixture。</summary>
    public static void ImportForced(
        IHostEnvironment env,
        IWorkflowService wf,
        OaBizHostOptions opts,
        ILogger? log = null)
    {
        FixtureBootstrap.ImportAll(env, wf, opts, log);
    }
}
