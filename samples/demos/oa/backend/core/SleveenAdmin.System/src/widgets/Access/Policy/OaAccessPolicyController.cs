using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Auth;

namespace SleveenAdmin.System.Access.Policy;

[Authorize]
[ApiController]
[ApiResult]
[Route("api/oa-access/policies")]
public sealed class OaAccessPolicyController(OaAccessPolicyService service) : ControllerBase
{
    [HttpGet]
    [Permission(OaAccessPermissions.PoliciesView)]
    public IActionResult List() => Ok(service.List());

    [HttpGet("{id:guid}")]
    [Permission(OaAccessPermissions.PoliciesView)]
    public IActionResult Get(Guid id)
    {
        var row = service.Get(id);
        return row is null ? NotFound() : Ok(row);
    }

    [HttpGet("attributes")]
    [Permission(OaAccessPermissions.PoliciesView)]
    public IActionResult Attributes() => Ok(new[]
    {
        "environment.ip", "environment.time", "environment.hour", "environment.weekday", "environment.date",
        "subject.userId", "subject.userName",
        "resource.path", "resource.method"
    });

    [HttpPost]
    [Permission(OaAccessPermissions.PoliciesEdit)]
    public IActionResult Create([FromBody] OaAccessPolicyEntity input) =>
        Ok(new { id = service.Create(input, BuildActorAttrs()) });

    [HttpPut("{id:guid}")]
    [Permission(OaAccessPermissions.PoliciesEdit)]
    public IActionResult Update(Guid id, [FromBody] OaAccessPolicyEntity input)
    {
        service.Update(id, input, BuildActorAttrs());
        return Ok();
    }

    [HttpPost("{id:guid}/action")]
    [Permission(OaAccessPermissions.PoliciesEdit)]
    public IActionResult SetAction(Guid id, [FromBody] ActionBody body)
    {
        service.SetAction(id, body.Action ?? "", BuildActorAttrs());
        return Ok();
    }

    [HttpPost("{id:guid}/status")]
    [Permission(OaAccessPermissions.PoliciesEdit)]
    public IActionResult SetStatus(Guid id, [FromBody] StatusBody body)
    {
        service.SetStatus(id, body.Status ?? "", BuildActorAttrs());
        return Ok();
    }

    [HttpDelete("{id:guid}")]
    [Permission(OaAccessPermissions.PoliciesDelete)]
    public IActionResult Delete(Guid id)
    {
        service.Delete(id);
        return Ok();
    }

    [HttpPost("trial")]
    [Permission(OaAccessPermissions.PoliciesTrial)]
    public IActionResult Trial([FromBody] TrialBody body)
    {
        var attrs = body.Attributes ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        return Ok(service.Trial(body.Draft, body.PolicyId, Normalize(attrs)));
    }

    Dictionary<string, string> BuildActorAttrs()
    {
        var path = HttpContext.Request.Path.Value ?? "";
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["environment.ip"] = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "",
            ["resource.path"] = path,
            ["resource.method"] = HttpContext.Request.Method
        };
        var uid = User.FindFirstValue("uid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var name = User.FindFirstValue(ClaimTypes.Name) ?? User.Identity?.Name ?? "";
        dict["subject.userId"] = uid;
        dict["subject.userName"] = name;
        return dict;
    }

    static Dictionary<string, string> Normalize(Dictionary<string, string> attrs)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in attrs)
            d[kv.Key.Trim().ToLowerInvariant()] = kv.Value ?? "";
        return d;
    }

    public sealed class ActionBody { public string? Action { get; set; } }
    public sealed class StatusBody { public string? Status { get; set; } }
    public sealed class TrialBody
    {
        public Guid? PolicyId { get; set; }
        public OaAccessPolicyEntity? Draft { get; set; }
        public Dictionary<string, string>? Attributes { get; set; }
    }
}
