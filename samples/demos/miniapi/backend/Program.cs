using sailflow.demo.miniapi.Endpoints;
using sailflow.demo.miniapi.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSailflowMiniDemo(builder.Configuration);

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/health", () => Results.Ok(new { ok = true, name = "sailflow.demo.miniapi" }));
app.MapDemoEndpoints();

app.MapFallbackToFile("index.html");

app.Run();
