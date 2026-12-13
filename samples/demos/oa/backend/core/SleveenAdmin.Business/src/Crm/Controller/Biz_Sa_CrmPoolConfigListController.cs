using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmpoolconfiglist")]
public class BizSaCrmPoolConfigListController : BizControllerBase<BizSaCrmPoolConfigRow>
{
    private readonly BizSaCrmPoolConfigService _service;
    public BizSaCrmPoolConfigListController(BizSaCrmPoolConfigService service) => _service = service;
    protected override BizServiceBase<BizSaCrmPoolConfigRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmPoolConfigList";
    [HttpPost("crm/poolconfig/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/poolconfig/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/poolconfig/save")] public IActionResult Save([FromBody] List<BizSaCrmPoolConfigRow> rows) => SaveCore(rows);
    [HttpPost("crm/poolconfig/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpGet("crm/poolconfig/get")]
    public IActionResult Get() => Ok(_service.GetOrCreate());
    [HttpPost("crm/poolconfig/savesingleton")]
    public IActionResult SaveSingleton([FromBody] BizSaCrmPoolConfigRow row) => Ok(_service.SaveSingleton(row));
}
