using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmoppstatustypelist")]
public class BizSaCrmOppStatusTypeListController : BizControllerBase<BizSaCrmOppStatusTypeRow>
{
    private readonly BizSaCrmOppStatusTypeService _service;
    public BizSaCrmOppStatusTypeListController(BizSaCrmOppStatusTypeService service) => _service = service;
    protected override BizServiceBase<BizSaCrmOppStatusTypeRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmOppStatusTypeList";
    [HttpPost("crm/oppstatustype/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/oppstatustype/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/oppstatustype/save")] public IActionResult Save([FromBody] List<BizSaCrmOppStatusTypeRow> rows) => SaveCore(rows);
    [HttpPost("crm/oppstatustype/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpPost("simplelist")] public IActionResult SimpleList() => Ok(_service.SimpleList());
}
