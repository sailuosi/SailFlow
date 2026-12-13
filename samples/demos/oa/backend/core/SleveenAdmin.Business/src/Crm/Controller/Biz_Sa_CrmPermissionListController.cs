using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmpermissionlist")]
public class BizSaCrmPermissionListController : BizControllerBase<BizSaCrmPermissionRow>
{
    private readonly BizSaCrmPermissionService _service;
    public BizSaCrmPermissionListController(BizSaCrmPermissionService service) => _service = service;
    protected override BizServiceBase<BizSaCrmPermissionRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmPermissionList";
    [HttpPost("crm/permission/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/permission/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/permission/save")] public IActionResult Save([FromBody] List<BizSaCrmPermissionRow> rows) => SaveCore(rows);
    [HttpPost("crm/permission/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpGet("crm/permission/bybiz/{bizType:int}/{bizOid:guid}")]
    public IActionResult ByBiz(int bizType, Guid bizOid) => Ok(_service.ListByBiz(bizType, bizOid));
}

