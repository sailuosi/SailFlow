using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Auth;

namespace SleveenAdmin.System.Access.Field;

[Authorize]
[ApiController]
[ApiResult]
[Route("api/oa-access/fields")]
public sealed class OaFieldSecurityController(OaFieldSecurityService service) : ControllerBase
{
    [HttpGet("entities")]
    [Permission(OaAccessPermissions.FieldsView)]
    public IActionResult Entities() => Ok(service.Entities());

    [HttpGet]
    [Permission(OaAccessPermissions.FieldsView)]
    public IActionResult List() => Ok(service.List());

    [HttpPost]
    [Permission(OaAccessPermissions.FieldsEdit)]
    public IActionResult Create([FromBody] OaFieldSecurityRuleEntity input) =>
        Ok(new { id = service.Create(input) });

    [HttpPut("{id:guid}")]
    [Permission(OaAccessPermissions.FieldsEdit)]
    public IActionResult Update(Guid id, [FromBody] OaFieldSecurityRuleEntity input)
    {
        service.Update(id, input);
        return Ok();
    }

    [HttpDelete("{id:guid}")]
    [Permission(OaAccessPermissions.FieldsDelete)]
    public IActionResult Delete(Guid id)
    {
        service.Delete(id);
        return Ok();
    }
}
