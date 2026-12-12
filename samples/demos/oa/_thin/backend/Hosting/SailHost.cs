using sailflow.biz.Approval;
using sailflow.biz.Hosting;
using sailflow.biz.query;
using sailflow.demo.oa.Crm;
using sailflow.demo.oa.Erp;
using sailflow.demo.oa.TimeOff;
using sailflow.demo.oa.WfShell;
using sailflow.hosting;
using sailflow.hub.Hosting;
using sailflow.service;

namespace sailflow.demo.oa.Hosting;

public static class SailHost
{
    public static IServiceCollection AddSailflowOaDemo(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DemoHostOptions>(configuration.GetSection(DemoHostOptions.SectionName));
        services.AddSingleton<OaDbFactory>();
        services.AddSingleton(sp =>
        {
            var dbFactory = sp.GetRequiredService<OaDbFactory>();
            var db = dbFactory.GetDb();
            var builder = SailConfigBizExtensions.CreateBuilder(configuration)
                .UseDatabase(db)
                .UseBizAssignees()
                .AddApprovalBusiness(client => new DemoTimeOffApproval(new DemoTimeOffService(client)))
                .AddApprovalBusiness(client => new DemoCrmDealApproval(new DemoCrmDealService(client)))
                .AddApprovalBusiness(client => new DemoCrmReceiptApproval(new DemoCrmReceiptService(client)));

            foreach (var kind in DemoErpBillKinds.Catalog.Keys)
            {
                var k = kind;
                builder.AddApprovalBusiness(client => new DemoErpBillApproval(new DemoErpBillService(client), k));
            }

            return builder
                .UseApprovalBusiness()
                .ConfigureServices(s =>
                {
                    s.UseOaSchema(seed: true);
                    s.UseForm();
                    s.UseResource(new OaResourceService());
                })
                .Build();
        });
        services.AddSingleton<IWorkflowService>(sp => new WorkflowService(sp.GetRequiredService<SailClient>()));
        services.AddSingleton(sp => new WorkflowQueryService(sp.GetRequiredService<SailClient>()));
        services.AddSingleton(sp => new SailCopytoService(sp.GetRequiredService<SailClient>()));

        services.AddSingleton(sp => new DemoTimeOffService(sp.GetRequiredService<SailClient>()));
        services.AddSingleton(sp => new DemoCrmDealService(sp.GetRequiredService<SailClient>()));
        services.AddSingleton(sp => new DemoCrmReceiptService(sp.GetRequiredService<SailClient>()));
        services.AddSingleton(sp => new DemoCrmFunnelService(sp.GetRequiredService<SailClient>()));
        services.AddSingleton(sp => new DemoErpBillService(sp.GetRequiredService<SailClient>()));
        services.AddSingleton(sp => new DemoErpMasterService(sp.GetRequiredService<SailClient>()));

        services.AddSingleton<ISailApprovalBusiness>(sp =>
            new DemoTimeOffApproval(sp.GetRequiredService<DemoTimeOffService>()));
        services.AddSingleton<ISailApprovalBusiness>(sp =>
            new DemoCrmDealApproval(sp.GetRequiredService<DemoCrmDealService>()));
        services.AddSingleton<ISailApprovalBusiness>(sp =>
            new DemoCrmReceiptApproval(sp.GetRequiredService<DemoCrmReceiptService>()));
        foreach (var kind in DemoErpBillKinds.Catalog.Keys)
        {
            var k = kind;
            services.AddSingleton<ISailApprovalBusiness>(sp =>
                new DemoErpBillApproval(sp.GetRequiredService<DemoErpBillService>(), k));
        }

        services.AddSingleton(sp =>
            new FormBizSubmitHost(
                new SailApprovalBusinessRegistry(sp.GetServices<ISailApprovalBusiness>()),
                sp.GetRequiredService<IWorkflowService>()));
        return services;
    }
}
