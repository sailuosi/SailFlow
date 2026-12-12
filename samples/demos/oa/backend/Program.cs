using sailflow.demo.oa.Crm;
using sailflow.demo.oa.Erp;
using sailflow.demo.oa.Hosting;
using sailflow.demo.oa.Identity;
using sailflow.demo.oa.TimeOff;
using sailflow.demo.oa.WfShell;
using sailflow.hosting;
using sailflow.service;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSailflowOaDemo(builder.Configuration);

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/health", () => Results.Ok(new { ok = true, name = "sailflow.demo.oa" }));
app.MapGet("/api/oa/schema/ensure", (SailClient client) =>
{
    var result = OaSchemaInitializer.InitDb(client, seed: true);
    return Results.Ok(new { ok = true, progress = result.Progress, seeded = result.SeededRows });
});

app.MapAuthEndpoints();
app.MapTimeOffEndpoints();
app.MapCrmEndpoints();
app.MapErpEndpoints();
app.MapWfEndpoints();

try
{
    using var scope = app.Services.CreateScope();
    var wf = scope.ServiceProvider.GetRequiredService<IWorkflowService>();
    var env = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();
    var opts = scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<DemoHostOptions>>().Value;
    FixtureBootstrap.ImportAll(env, wf, opts, app.Logger);
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "fixture bootstrap skipped");
}

app.MapFallbackToFile("index.html");

app.Run();
