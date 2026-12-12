using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmcontactlist")]
public class BizSaCrmContactListController : BizControllerBase<BizSaCrmContactRow>
{
    private readonly BizSaCrmContactService _service;
    public BizSaCrmContactListController(BizSaCrmContactService service) => _service = service;
    protected override BizServiceBase<BizSaCrmContactRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmContactList";
    [HttpPost("crm/contact/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/contact/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/contact/save")] public IActionResult Save([FromBody] List<BizSaCrmContactRow> rows) => SaveCore(rows);
    [HttpPost("crm/contact/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpPost("simplelist")]
    public IActionResult SimpleList() => Ok(_service.SimpleList());

}
