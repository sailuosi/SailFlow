using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmskulist")]
public class BizSaCrmSkuListController : BizControllerBase<BizSaCrmSkuRow>
{
    private readonly BizSaCrmSkuService _service;
    public BizSaCrmSkuListController(BizSaCrmSkuService service) => _service = service;
    protected override BizServiceBase<BizSaCrmSkuRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmSkuList";
    [HttpPost("crm/sku/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/sku/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/sku/save")] public IActionResult Save([FromBody] List<BizSaCrmSkuRow> rows) => SaveCore(rows);
    [HttpPost("crm/sku/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpPost("simplelist")]
    public IActionResult SimpleList() => Ok(_service.SimpleList());

}
