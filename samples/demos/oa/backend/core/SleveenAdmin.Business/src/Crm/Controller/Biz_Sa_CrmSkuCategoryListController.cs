using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmskucategorylist")]
public class BizSaCrmSkuCategoryListController : BizControllerBase<BizSaCrmSkuCategoryRow>
{
    private readonly BizSaCrmSkuCategoryService _service;
    public BizSaCrmSkuCategoryListController(BizSaCrmSkuCategoryService service) => _service = service;
    protected override BizServiceBase<BizSaCrmSkuCategoryRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmSkuCategoryList";
    [HttpPost("crm/skucategory/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/skucategory/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/skucategory/save")] public IActionResult Save([FromBody] List<BizSaCrmSkuCategoryRow> rows) => SaveCore(rows);
    [HttpPost("crm/skucategory/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpPost("simplelist")] public IActionResult SimpleList() => Ok(_service.SimpleList());
}
