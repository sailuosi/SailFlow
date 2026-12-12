using Microsoft.Extensions.Options;
using sailflow.demo.oa.Hosting;

namespace sailflow.demo.oa.Identity;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/oa/auth");

        api.MapGet("/users", () => Results.Ok(new
        {
            ok = true,
            items = OaResourceService.SeedUsers.Select(u => new
            {
                userId = u.UserId,
                userName = u.UserName,
                orgName = u.OrgName
            })
        }));

        api.MapPost("/login", (LoginRequest body, IOptions<DemoHostOptions> opts) =>
        {
            var id = string.IsNullOrWhiteSpace(body.UserId) ? opts.Value.DefaultUserId : body.UserId!.Trim();
            var hit = OaResourceService.SeedUsers
                .FirstOrDefault(u => string.Equals(u.UserId, id, StringComparison.OrdinalIgnoreCase));
            if (hit.UserId == null)
                return Results.BadRequest(new { ok = false, message = "unknown user" });

            return Results.Ok(new
            {
                ok = true,
                token = "demo-" + hit.UserId,
                userId = hit.UserId,
                userName = hit.UserName,
                orgName = hit.OrgName
            });
        });

        api.MapGet("/menu", () => Results.Ok(MenuCatalog.Build()));

        return app;
    }

    public sealed class LoginRequest
    {
        public string? UserId { get; set; }
    }
}
