using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Auth;

namespace SleveenAdmin.System.Access.Constraint;

[Authorize]
[ApiController]
[ApiResult]
[Route("api/oa-access/constraints")]
public sealed class OaConstraintRuleController(OaConstraintRuleService service) : ControllerBase
{
    [HttpGet]
    [Permission(OaAccessPermissions.ConstraintsView)]
    public IActionResult List() => Ok(service.List());

    [HttpGet("{id:guid}")]
    [Permission(OaAccessPermissions.ConstraintsView)]
    public IActionResult Get(Guid id)
    {
        var row = service.Get(id);
        return row is null ? NotFound() : Ok(row);
    }

    [HttpPost]
    [Permission(OaAccessPermissions.ConstraintsEdit)]
    public IActionResult Create([FromBody] SaveBody body) =>
        Ok(new { id = service.Create(body.Rule ?? new(), body.Items) });

    [HttpPut("{id:guid}")]
    [Permission(OaAccessPermissions.ConstraintsEdit)]
    public IActionResult Update(Guid id, [FromBody] SaveBody body)
    {
        service.Update(id, body.Rule ?? new(), body.Items);
        return Ok();
    }

    [HttpPost("{id:guid}/status")]
    [Permission(OaAccessPermissions.ConstraintsEdit)]
    public IActionResult SetStatus(Guid id, [FromBody] StatusBody body)
    {
        service.SetStatus(id, body.Status ?? "");
        return Ok();
    }

    [HttpDelete("{id:guid}")]
    [Permission(OaAccessPermissions.ConstraintsDelete)]
    public IActionResult Delete(Guid id)
    {
        service.Delete(id);
        return Ok();
    }

    public sealed class SaveBody
    {
        public OaConstraintRuleEntity? Rule { get; set; }
        public List<OaConstraintRuleItemEntity>? Items { get; set; }
    }

    public sealed class StatusBody { public string? Status { get; set; } }
}
