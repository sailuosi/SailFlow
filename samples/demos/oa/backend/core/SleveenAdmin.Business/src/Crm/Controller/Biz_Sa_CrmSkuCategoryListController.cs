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
    [HttpPost("sh/skucategory")]
    public IActionResult Selector([FromBody] JsonElement body)
    {
        var keyword = body.TryGetProperty("keyword", out var k) ? k.GetString()
            : body.TryGetProperty("txt", out var t) ? t.GetString()
            : body.TryGetProperty("Keyword", out var K) ? K.GetString() : null;
        var top = 50;
        if (body.TryGetProperty("top", out var topEl) && topEl.TryGetInt32(out var n)) top = n;
        Guid? excludeOid = null;
        if ((body.TryGetProperty("excludeOid", out var ex) || body.TryGetProperty("ExcludeOid", out ex))
            && ex.ValueKind == JsonValueKind.String
            && Guid.TryParse(ex.GetString(), out var g)
            && g != Guid.Empty)
            excludeOid = g;
        return Ok(_service.LoadSelector(keyword, top, excludeOid));
    }
    [HttpGet("crm/skucategory/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/skucategory/save")] public IActionResult Save([FromBody] List<BizSaCrmSkuCategoryRow> rows) => SaveCore(rows);
    [HttpPost("crm/skucategory/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpPost("simplelist")] public IActionResult SimpleList() => Ok(_service.SimpleList());
}
