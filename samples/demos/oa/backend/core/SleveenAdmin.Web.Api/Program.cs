using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SleveenAdmin.Business.Ai;
using SleveenAdmin.Business.Ai.Controller;
using SleveenAdmin.Business.Portal;
using SleveenAdmin.Business.Portal.Controller;
using SleveenAdmin.Officeman.Ebook;
using SleveenAdmin.Officeman.Ebook.Controller;
using SleveenAdmin.Oa.Hosting;
using SleveenAdmin.Oa.Mail.Controller;
using SleveenAdmin.Foundation;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Auth;
using SleveenAdmin.Foundation.Configuration;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.Diagnostics;
using SleveenAdmin.Foundation.Models;
using SleveenAdmin.Foundation.Options;
using SleveenAdmin.Foundation.Storage;
using SleveenAdmin.System;
using SleveenAdmin.System.Author;
using SleveenAdmin.System.User.Controller;
using SleveenAdmin.System.Online.Hubs;
using SleveenAdmin.System.Notice.Hubs;
using Microsoft.AspNetCore.SignalR;
using SleveenAdmin.System.Tenant.Controller;
using SleveenAdmin.Sailflow.Controller;
using SleveenAdmin.Sailflow.Biz.Hosting;
using SleveenAdmin.Sailflow.Hosting;
using SleveenAdmin.Web.Api;
using SleveenAdmin.Web.Api.Auth;
using SleveenAdmin.Web.Api.Bootstrap;
using SleveenAdmin.Web.Api.Scheduling;
using SleveenAdmin.Web.Api.Swagger;
using SleveenAdmin.Web.Api.Spa;
using sailflow.hosting;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
    builder.Logging.AddDevConsoleFormatter();

builder.Configuration.AddMooJsonShards(builder.Environment);
// 兼容旧路径 Configration/llm.json（ModelProvider 覆盖 Ai 密钥）
builder.Configuration.AddJsonFile(
    Path.Combine(builder.Environment.ContentRootPath, "Configration", "llm.json"),
    optional: true,
    reloadOnChange: true);

builder.Services.AddMooProjectOptions(builder.Configuration);
builder.Services.AddMooSQL(builder.Configuration);
builder.Services.AddSleveenAdminFoundationServices();
builder.Services.AddSailflowHost(builder.Configuration);
builder.Services.AddSleveenAdminSystem(builder.Configuration);
builder.Services.AddSleveenAdminAi(builder.Configuration);
builder.Services.AddSleveenAdminPortal();
builder.Services.AddSleveenAdminOfficeman();
builder.Services.AddSleveenAdminOa();
builder.Services.AddSleveenAdminHangfire(builder.Configuration);
builder.Services.AddSignalR();
builder.Services.AddSingleton<IUserIdProvider, NoticeUserIdProvider>();
builder.Services.AddSleveenAdminWebApiServices();

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
          ?? throw new InvalidOperationException("Jwt configuration is required.");

builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
// 显式注册 IAuthorizationHandler（与源生成 AsSelf 并存，确保策略能解析到 Handler）
builder.Services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            RoleClaimType = "role"
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                    context.Token = accessToken;
                return Task.CompletedTask;
            },
            OnAuthenticationFailed = context =>
            {
                if (context.Exception is SecurityTokenExpiredException)
                    context.HttpContext.Items["TokenExpired"] = true;
                return Task.CompletedTask;
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                if (context.Response.HasStarted)
                    return;

                var expired = context.HttpContext.Items.ContainsKey("TokenExpired");
                var code = expired ? ApiResultCodes.TokenExpired : ApiResultCodes.Unauthorized;
                var msg = expired ? "Token 已过期" : "未授权";
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(ApiResult.Fail(msg, code));
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthRoles.SuperAdmin, policy =>
        policy.RequireAssertion(ctx => AuthPrincipalHelper.BypassesPermissionCheck(ctx.User)));
});

builder.Services.AddScoped<OaFieldSecurityResultFilter>();
builder.Services.AddControllers(options =>
    {
        options.Filters.Add<GlobalExceptionFilter>();
        options.Filters.AddService<OaFieldSecurityResultFilter>();
    })
    .AddJsonOptions(options =>
    {
        // 保持实体属性名原样（Sa_Crm*OID / SYS_*），避免 CamelCase 变成 sa_Crm* / syS_*
        options.JsonSerializerOptions.PropertyNamingPolicy = null;
        // 入参仍按大小写不敏感绑定，兼容前端 camelCase / PascalCase
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        // Biz 前端新增常传 id: null；非空 Guid 默认无法反序列化
        options.JsonSerializerOptions.Converters.Add(new NullableGuidJsonConverter());
        // fminput datetime 绑定值为 yyyy-MM-dd HH:mm:ss，默认 STJ 只接受 ISO 8601
        options.JsonSerializerOptions.Converters.Add(new FlexibleDateTimeJsonConverter());
        options.JsonSerializerOptions.Converters.Add(new FlexibleNullableDateTimeJsonConverter());
    })
    .AddApplicationPart(typeof(BizSysUserListController).Assembly)
    .AddApplicationPart(typeof(AiChatController).Assembly)
    .AddApplicationPart(typeof(BizSysPortalListController).Assembly)
    .AddApplicationPart(typeof(BizSysTenantListController).Assembly)
    .AddApplicationPart(typeof(ProbeController).Assembly)
    .AddApplicationPart(typeof(WfLeaveController).Assembly)
    .AddApplicationPart(typeof(BizSaEbMatListController).Assembly)
    .AddApplicationPart(typeof(OaMailController).Assembly);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "sleveen-oa API", Version = "v1" });
    // Nested DTOs with the same short name (e.g. Controller+SortBatchRequest) collide on default schemaId.
    c.CustomSchemaIds(t => (t.FullName ?? t.Name).Replace('+', '.'));
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer"
    });
    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("DevCors", policy =>
        policy.WithOrigins("http://localhost:9527", "http://127.0.0.1:9527")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

builder.Services.AddSleveenAdminFrontend(builder.Configuration, builder.Environment);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
    try
    {
        // 七域（含 sail）仅经 AppDbInitOrchestrator（DbInit.Enabled / Dev API）
        var appDb = scope.ServiceProvider.GetRequiredService<AppDbInitOrchestrator>();
        var appResult = await appDb.RunAutoAsync();
        if (appResult.Skipped)
            logger.LogInformation("DbInit skipped: {Reason}", appResult.Reason);
        else
            logger.LogInformation("DbInit domains: {Domains}", string.Join(',', appResult.Domains));

        AuthorServices.Configure(scope.ServiceProvider.GetRequiredService<AuthCacheService>());

        // 兼容：仅当 Sail:Host:InitSchema/Seed 显式开启时解析 Client 并尝试 fixture
        try
        {
            _ = scope.ServiceProvider.GetService<SailClient>();
            SailFixtureSeed.TryImport(scope.ServiceProvider, app.Environment, logger);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Sail host resolve/seed skipped.");
        }
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Database initialization skipped; check DBCoonfig:Connections (default SQLite App_Data/sleveenadmin.db).");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger(options =>
    {
        options.CustomDocumentSerializer = new SwaggerUiCompatDocumentSerializer();
    });
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "sleveen-oa API v1");
    });
    app.UseCors("DevCors");
}

// /dev/* 静态运维页：非 Development 一律 404（须在 SPA / YARP 之前）
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/dev") && !app.Environment.IsDevelopment())
    {
        ctx.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    await next();
});
app.UseStaticFiles(); // wwwroot（含 /dev/dbinit.html）

app.UseSleveenAdminStaticFrontend();

var fileStorage = app.Services.GetRequiredService<LocalFileStorage>();
fileStorage.EnsureRootExists();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(fileStorage.RootPath),
    RequestPath = fileStorage.PublicPathPrefix
});

app.UseAuthentication();
app.UseMiddleware<OaAccessPolicyMiddleware>();
app.UseAuthorization();
app.UseSleveenAdminHangfire();
//app.UseMiddleware<VisitLogMiddleware>();
app.MapControllers();
app.MapHub<OnlineUserHub>("/hubs/online");
app.MapHub<MessageHub>("/hubs/message");
app.MapSleveenAdminFrontend();

await app.RunAsync();
