using System.Security.Claims;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SleveenAdmin.Foundation.Options;
using SleveenAdmin.System.Access.Policy;

namespace SleveenAdmin.Web.Api.Auth;

/// <summary>认证后、授权前：按访问策略拦截 HTTP 请求。</summary>
public sealed class OaAccessPolicyMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        OaAccessPolicyService policies,
        IOptions<OaAccessOptions> options,
        ILogger<OaAccessPolicyMiddleware> logger)
    {
        var opts = options.Value;
        if (!opts.AccessPolicyEnabled)
        {
            await next(context);
            return;
        }

        // 登录/验证码/健康检查等放行
        var path = context.Request.Path.Value ?? "";
        if (IsAnonymousPath(path))
        {
            await next(context);
            return;
        }

        if (context.User?.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        try
        {
            var attrs = BuildAttributes(context, opts.ConditionTimeZone);
            var deny = policies.EvaluateRequest(attrs, out var hitCode);
            if (deny != null)
            {
                logger.LogWarning("Access policy Deny: {Code} user={User} path={Path}", deny, attrs.GetValueOrDefault("subject.userName"), path);
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(JsonSerializer.Serialize(new
                {
                    code = "ACCESS_DENIED_POLICY",
                    msg = $"访问被策略拒绝: {deny}",
                    data = (object?)null
                }));
                return;
            }

            if (hitCode != null)
                logger.LogDebug("Access policy hit {Code} (non-deny)", hitCode);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Access policy middleware failed; allowing request path={Path}", path);
        }

        await next(context);
    }

    static bool IsAnonymousPath(string path) =>
        path.StartsWith("/api/auth/login", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith("/api/auth/captcha", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith("/api/auth/refresh", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith("/health", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase);

    static Dictionary<string, string> BuildAttributes(HttpContext ctx, string timeZoneId)
    {
        var tz = ResolveTimeZone(timeZoneId);
        var now = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, tz);
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["environment.ip"] = ctx.Connection.RemoteIpAddress?.ToString() ?? "",
            ["environment.date"] = now.ToString("yyyy-MM-dd"),
            ["environment.time"] = now.ToString("HH:mm:ss"),
            ["environment.hour"] = now.Hour.ToString(),
            ["environment.weekday"] = (((int)now.DayOfWeek + 6) % 7 + 1).ToString(), // Mon=1
            ["resource.path"] = ctx.Request.Path.Value ?? "",
            ["resource.method"] = ctx.Request.Method,
            ["subject.userId"] = ctx.User.FindFirstValue("uid") ?? "",
            ["subject.userName"] = ctx.User.FindFirstValue(ClaimTypes.Name) ?? ctx.User.Identity?.Name ?? ""
        };
        return dict;
    }

    static TimeZoneInfo ResolveTimeZone(string id)
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("China Standard Time"); }
            catch { return TimeZoneInfo.Local; }
        }
    }
}
