using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using sailflow.AI.Configuration;
using sailflow.AI.Hosting;
using sailflow.AI.Service;
using sailflow.biz.Hosting;
using sailflow.biz.query;
using sailflow.data.Hosting;
using sailflow.hosting;
using sailflow.hooks;
using sailflow.log;
using sailflow.service;
using sailflow.hub.Hosting;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Sailflow.Assignee;
using SleveenAdmin.Sailflow.Auth;
using SleveenAdmin.Sailflow.Biz.Hosting;
using SleveenAdmin.Sailflow.BizMirror;
using SleveenAdmin.Sailflow.ConditionVars;
using SleveenAdmin.Sailflow.FormBiz;
using SleveenAdmin.Sailflow.Hooks;
using SleveenAdmin.Sailflow.Integration.UnifiedReport;
using SleveenAdmin.Sailflow.Operations;
using SleveenAdmin.Sailflow.Resource;
using SleveenAdmin.Sailflow.SideEffects;
using SleveenAdmin.Sailflow.Timeout;
using SleveenAdmin.Sailflow.Utility;
using mooSQL.data;

namespace SleveenAdmin.Sailflow.Hosting;

public static class SailflowHostSetup
{
    public static IServiceCollection AddSailflowHost(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.Configure<SailHostOptions>(configuration.GetSection(SailHostOptions.SectionName));
        services.Configure<SleveenAdmin.Sailflow.Biz.Hosting.OaBizHostOptions>(
            configuration.GetSection(SleveenAdmin.Sailflow.Biz.Hosting.OaBizHostOptions.SectionName));
        var hostOpts = configuration.GetSection(SailHostOptions.SectionName).Get<SailHostOptions>()
                       ?? new SailHostOptions();
        if (!hostOpts.Enabled)
            return services;

        // DbPosition：Sail:Host:DbPosition 可覆盖；未配置回落 SailflowDefaults.DbPosition
        var dbPosition = hostOpts.RequireDbPosition();
        SailflowDefaults.DbPosition = dbPosition;

        services.Configure<UnifiedReportOptions>(configuration.GetSection(UnifiedReportOptions.SectionName));
        services.AddHttpClient(nameof(UnifiedReportClient), (sp, http) =>
        {
            var opts = sp.GetRequiredService<IOptions<UnifiedReportOptions>>().Value;
            var timeoutMs = Math.Max(opts.ReadTimeoutMs, opts.ConnectTimeoutMs);
            http.Timeout = TimeSpan.FromMilliseconds(Math.Max(timeoutMs, 1000));
        });
        services.AddHttpClient(SailProcessExtraHttpTriggerHook.HttpClientName, http =>
        {
            http.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddSingleton<UnifiedReportClient>();

        // DBCash 经 AddMooSql 绑定；日常建表走 AppDbInitOrchestrator 的 sail 域 / Probe。
        // 仅当 Sail:Host:InitSchema=true 时才在单例构建时 EnsureSchemaOnce。
        services.AddSingleton(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<SailHostOptions>>().Value;
            var pos = opts.RequireDbPosition();
            SailflowDefaults.DbPosition = pos;
            var client = SailCash.GetOrCreate(() => BuildClient(sp, configuration, pos));
            if (opts.InitSchema)
                SailCash.EnsureSchemaOnce(client, opts);
            if (client.HookOutboxDrainCts == null)
                client.HookOutboxDrainCts = HookOutboxDrainLoop.StartBackground(client, client.HookOutboxOptions);
            return client;
        });

        services.AddScoped<IWorkflowService, WorkflowService>();
        services.AddScoped<WorkflowQueryService>();
        services.AddScoped<IAiModelDataService, AiModelDataService>();
        services.AddSleveenAdminSailflowServices();

        services.AddSailFormBiz();
        services.AddSailOperationHandlers();

        services.AddScoped<SailOpinionMentionNotify>();
        services.AddSingleton<InboxNoticeWriter>();
        services.AddSingleton<OaInboxTasksNotifier>();
        services.AddScoped<ISailOpinionAuthFactor, SailPasswordOpinionAuthFactor>();
        services.AddScoped<ISailOpinionAuthFactor, SailCaOpinionAuthFactor>();
        services.AddScoped<SailOpinionAuthService>();

        services.AddSingleton<SailProcessAlertNotify>();
        if (hostOpts.EnableJobs)
        {
            services.AddSailNodePolicyJobs();
            services.AddHostedService<SailProcessAlertJobWorker>();
        }

        if (hostOpts.EagerBuild)
            services.AddHostedService<SailCashWarmupHostedService>();

        var aiOpts = AiAppConfigProviderOptions.Load(configuration);
        ApiKeyCryptoHelper.Configure(aiOpts);

        return services;
    }

    static SailClient BuildClient(IServiceProvider sp, IConfiguration configuration, int dbPosition)
    {
        _ = sp.GetRequiredService<DBInsCash>();
        SailflowDefaults.DbPosition = dbPosition;
        var client = SailConfigBizExtensions.CreateBuilder(configuration)
            .UseLocalClock()
            .UseBizJson()
            .UseBizRules()
            .UseBizAction()
            .UseBizAssignees()
            .UseBizData()
            .UseDataLifecycleFromConfig(configuration)
            .UseSleveenConsoleSailLog(
                log => log.MinimumLevel = SailLogLevel.Trace,
                console => console.UseColors = true)
            .UseDebugConsoleHook()
            .UseEndTextLocalize()
            .UseFlowEventFileLog()
            .UseApprovalBusinessForHostFormBiz()
            .UseBizFlowFieldsHook()
            .UseBizMirrorHook()
            .UseNodePolicyTimeoutStamp()
            .UseNodePolicyAutoApproveHook()
            .UseProcessExtraRuntime(sp)
            .UseProcessAlertRuntime(sp)
            .UsePortalScheduleTaskNotifier(sp)
            .UseSleveenOrgResource()
            .UseInstanceLockCleaner(o =>
            {
                o.Period = TimeSpan.FromMinutes(5);
                o.IdleTtl = TimeSpan.FromMinutes(15);
            })
            .ConfigureServices(s =>
            {
                s.UseDatabase(
                    _ => DBCash.GetDBInstance(dbPosition),
                    dbPosition);
                s.UseBizLocalize();
                s.UseForm();
                s.UseBizAI(o =>
                {
                    o.RegisterExecutor = true;
                    o.EnsureTables = false;
                });
                s.AddTasksNotifier(
                    sp.GetRequiredService<OaInboxTasksNotifier>(),
                    o =>
                    {
                        o.Match = HookMatch.All;
                        o.TaskKinds =
                        [
                            TaskNotifyKind.Created,
                            TaskNotifyKind.Reopened,
                            TaskNotifyKind.Entrusted,
                            TaskNotifyKind.Urged,
                        ];
                    });
                s.AddCopytoNotifier(
                    "sail.oa.copyto",
                    (ctx, ct) =>
                    {
                        _ = ct;
                        DeliverCopyto(sp, ctx);
                        return Task.CompletedTask;
                    },
                    o =>
                    {
                        o.Match = HookMatch.All;
                        o.CopytoKinds = [CopytoNotifyKind.Created];
                    });
            })
            .Build();

        try
        {
            var repaired = SailLegacyAssigneeXmlRepair.RepairStoredProcesses(client.UseRunSQL());
            if (repaired > 0)
            {
                sp.GetRequiredService<ILoggerFactory>()
                    .CreateLogger("SailLegacyAssigneeXmlRepair")
                    .LogInformation("Rewrote legacy ApproverPick/StarterPick BPMN on {Count} process definition(s).", repaired);
            }
        }
        catch (Exception ex)
        {
            sp.GetRequiredService<ILoggerFactory>()
                .CreateLogger("SailLegacyAssigneeXmlRepair")
                .LogWarning(ex, "Legacy assignee BPMN repair skipped.");
        }

        client.UseSleveenOrgLookups(configuration);
        client.UseSleveenNodePolicyAssignee(configuration);
        client.UseSleveenPreselectAssignees(new SleveenPreselectAssigneeStore(client));
        client.UseSleveenPickedAssignees();
        client.UseSailBizConditionPrepares();

        if (client.DataLifecycleOptions?.LogSinkKind == EngineLogSinkKind.HostLogger)
            client.useHostLoggerLogSink(sp.GetRequiredService<ILoggerFactory>());

        var hostOpts = sp.GetRequiredService<IOptions<SailHostOptions>>().Value;
        client.useConfig(c => c.DualWriteTaskMsg = hostOpts.DualWriteTaskMsg);

        return client;
    }

    static void DeliverCopyto(IServiceProvider sp, CopytoNotifyContext ctx)
    {
        if (ctx == null || string.IsNullOrWhiteSpace(ctx.UserId))
            return;

        var sail = sp.GetService<SailClient>();
        if (sail != null && sail.IsProcessDebugByInstance(ctx.ProcessInstanceId))
            return;

        var writer = sp.GetRequiredService<InboxNoticeWriter>();
        var from = string.IsNullOrWhiteSpace(ctx.CreatorName) ? ctx.CreatorId : ctx.CreatorName;
        var taskName = string.IsNullOrWhiteSpace(ctx.TaskName) ? ctx.ProcessName : ctx.TaskName;
        var title = $"抄送 · {taskName ?? "流程"}";
        writer.Deliver(new InboxDeliverRequest
        {
            Title = title,
            Content = $"{from ?? "同事"}将「{taskName ?? ctx.ProcessCode ?? "流程"}」抄送给你"
                + (string.IsNullOrWhiteSpace(ctx.Reason) ? "" : $"：{ctx.Reason}"),
            Category = InboxNoticeWriter.CategoryCopyto,
            Link = "/sail/task-copyto",
            SourceKey = string.IsNullOrWhiteSpace(ctx.ProcessCopytoId)
                ? null
                : $"copyto:{ctx.ProcessCopytoId}:{ctx.UserId}",
            CreatorAccount = ctx.CreatorId,
            ReceiverAccounts = [ctx.UserId.Trim()]
        });
    }
}
