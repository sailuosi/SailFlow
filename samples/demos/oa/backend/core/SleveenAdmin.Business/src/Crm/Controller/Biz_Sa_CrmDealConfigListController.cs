using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmdealconfiglist")]
public class BizSaCrmDealConfigListController : BizControllerBase<BizSaCrmDealConfigRow>
{
    private readonly BizSaCrmDealConfigService _service;
    public BizSaCrmDealConfigListController(BizSaCrmDealConfigService service) => _service = service;
    protected override BizServiceBase<BizSaCrmDealConfigRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmDealConfigList";
    [HttpPost("crm/dealconfig/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/dealconfig/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/dealconfig/save")] public IActionResult Save([FromBody] List<BizSaCrmDealConfigRow> rows) => SaveCore(rows);
    [HttpPost("crm/dealconfig/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpGet("crm/dealconfig/get")]
    public IActionResult Get() => Ok(_service.GetOrCreate());
    [HttpPost("crm/dealconfig/savesingleton")]
    public IActionResult SaveSingleton([FromBody] BizSaCrmDealConfigRow row) => Ok(_service.SaveSingleton(row));
}
