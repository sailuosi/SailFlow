using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.Foundation.Auth;

namespace SleveenAdmin.System.Access.Catalog;

[Authorize]
[ApiController]
[ApiResult]
[Route("api/oa-access/permissions")]
public sealed class OaPermissionCatalogController(OaPermissionCatalogService catalog) : ControllerBase
{
    [HttpGet]
    [Permission(OaAccessPermissions.PermissionsView)]
    public IActionResult List() => Ok(catalog.List());
}
