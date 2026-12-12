using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmoppstagelist")]
public class BizSaCrmOppStageListController : BizControllerBase<BizSaCrmOppStageRow>
{
    private readonly BizSaCrmOppStageService _service;
    public BizSaCrmOppStageListController(BizSaCrmOppStageService service) => _service = service;
    protected override BizServiceBase<BizSaCrmOppStageRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmOppStageList";
    [HttpPost("crm/oppstage/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/oppstage/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/oppstage/save")] public IActionResult Save([FromBody] List<BizSaCrmOppStageRow> rows) => SaveCore(rows);
    [HttpPost("crm/oppstage/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpPost("simplelist")]
    public IActionResult SimpleList() => Ok(_service.SimpleList());

}
