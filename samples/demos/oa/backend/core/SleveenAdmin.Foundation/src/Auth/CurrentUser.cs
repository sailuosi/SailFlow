using System.Security.Claims;
using SleveenAdmin.Foundation.Tenant;

namespace SleveenAdmin.Foundation.Auth;

public static class CurrentUser
{
    public static Guid? GetUserId(ClaimsPrincipal? user)
    {
        var uid = user?.FindFirstValue("uid");
        return Guid.TryParse(uid, out var id) ? id : null;
    }

    public static Guid? GetTenantId(ClaimsPrincipal? user)
    {
        var tid = user?.FindFirstValue(TenantClaimTypes.TenantId);
        return Guid.TryParse(tid, out var id) ? id : null;
    }

    public static string? GetAccount(ClaimsPrincipal? user)
    {
        if (user == null) return null;

        foreach (var type in AccountClaimTypes)
        {
            var value = user.FindFirstValue(type);
            if (!string.IsNullOrWhiteSpace(value))
                return value.Trim();
        }

        var name = user.Identity?.Name;
        return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
    }

    static readonly string[] AccountClaimTypes =
    [
        ClaimTypes.Name,
        "unique_name",
        ClaimTypes.NameIdentifier,
        "sub"
    ];
}
