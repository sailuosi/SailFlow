using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmopplinelist")]
public class BizSaCrmOppLineListController : BizControllerBase<BizSaCrmOppLineRow>
{
    private readonly BizSaCrmOppLineService _service;
    public BizSaCrmOppLineListController(BizSaCrmOppLineService service) => _service = service;
    protected override BizServiceBase<BizSaCrmOppLineRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmOppLineList";
    [HttpPost("crm/oppline/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/oppline/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/oppline/save")] public IActionResult Save([FromBody] List<BizSaCrmOppLineRow> rows) => SaveCore(rows);
    [HttpPost("crm/oppline/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
}
