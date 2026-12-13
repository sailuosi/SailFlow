using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmlimitconfiglist")]
public class BizSaCrmLimitConfigListController : BizControllerBase<BizSaCrmLimitConfigRow>
{
    private readonly BizSaCrmLimitConfigService _service;
    public BizSaCrmLimitConfigListController(BizSaCrmLimitConfigService service) => _service = service;
    protected override BizServiceBase<BizSaCrmLimitConfigRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmLimitConfigList";
    [HttpPost("crm/limitconfig/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/limitconfig/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/limitconfig/save")] public IActionResult Save([FromBody] List<BizSaCrmLimitConfigRow> rows) => SaveCore(rows);
    [HttpPost("crm/limitconfig/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
}
