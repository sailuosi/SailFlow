using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using SleveenAdmin.Foundation.Options;
using SleveenAdmin.System.Access.Field;

namespace SleveenAdmin.Web.Api.Auth;

/// <summary>对标注了实体码的成功响应做字段打码（样例：identity.user / crm.account）。</summary>
public sealed class OaFieldSecurityResultFilter(
    OaFieldSecurityService fields,
    IOptions<OaAccessOptions> options) : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (!options.Value.FieldSecurityEnabled) return;
        if (context.Result is not ObjectResult { Value: not null } obj) return;

        var entity = ResolveEntity(context.HttpContext.Request.Path.Value ?? "");
        if (entity == null) return;

        var userIdText = context.HttpContext.User.FindFirstValue("uid");
        Guid? userId = Guid.TryParse(userIdText, out var g) ? g : null;
        // 首版：仅按 User 目标打码；Duty/PostType 码集留空（规则配 User 即可演示）
        var masked = fields.MaskObject(obj.Value, entity, userId, []);
        obj.Value = masked;
    }

    public void OnResultExecuted(ResultExecutedContext context) { }

    static string? ResolveEntity(string path)
    {
        if (path.Contains("/biz/sysuserlist", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/api/user", StringComparison.OrdinalIgnoreCase))
            return "identity.user";
        if (path.Contains("/crm/account", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("sacrmaccount", StringComparison.OrdinalIgnoreCase))
            return "crm.account";
        return null;
    }
}
