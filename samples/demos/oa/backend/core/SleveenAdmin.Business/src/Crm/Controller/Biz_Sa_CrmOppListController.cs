using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmopplist")]
public class BizSaCrmOppListController : BizControllerBase<BizSaCrmOppRow>
{
    private readonly BizSaCrmOppService _service;
    public BizSaCrmOppListController(BizSaCrmOppService service) => _service = service;
    protected override BizServiceBase<BizSaCrmOppRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmOppList";
    [HttpPost("crm/opp/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/opp/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/opp/save")] public IActionResult Save([FromBody] List<BizSaCrmOppRow> rows) => SaveCore(rows);
    [HttpPost("crm/opp/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpPost("simplelist")]
    public IActionResult SimpleList() => Ok(_service.SimpleList());

}
