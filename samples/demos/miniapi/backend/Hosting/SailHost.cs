using sailflow.biz.Hosting;
using sailflow.biz.query;
using sailflow.hosting;
using sailflow.hub.Hosting;
using sailflow.samples.Schema;
using sailflow.service;

namespace sailflow.demo.miniapi.Hosting;

public static class SailHost
{
    public static IServiceCollection AddSailflowMiniDemo(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DemoHostOptions>(configuration.GetSection(DemoHostOptions.SectionName));
        services.AddSingleton<DemoDbFactory>();
        services.AddSingleton(sp =>
        {
            var dbFactory = sp.GetRequiredService<DemoDbFactory>();
            var db = dbFactory.GetDb();
            return SailConfigBizExtensions.CreateBuilder(configuration)
                .UseDatabase(db)
                .UseBizAssignees()
                .ConfigureServices(s =>
                {
                    s.UseSampleSchema(seed: true, includeAi: false);
                    s.UseForm();
                    s.UseResource(new DemoResourceService());
                })
                .Build();
        });
        services.AddSingleton<IWorkflowService>(sp => new WorkflowService(sp.GetRequiredService<SailClient>()));
        services.AddSingleton(sp => new WorkflowQueryService(sp.GetRequiredService<SailClient>()));
        return services;
    }
}
