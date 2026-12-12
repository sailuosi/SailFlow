using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmdeallist")]
public class BizSaCrmDealListController : BizControllerBase<BizSaCrmDealRow>
{
    private readonly BizSaCrmDealService _service;
    public BizSaCrmDealListController(BizSaCrmDealService service) => _service = service;
    protected override BizServiceBase<BizSaCrmDealRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmDealList";
    [HttpPost("crm/deal/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/deal/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/deal/save")] public IActionResult Save([FromBody] List<BizSaCrmDealRow> rows) => SaveCore(rows);
    [HttpPost("crm/deal/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpGet("crm/deal/qlines/{id:guid}")] public IActionResult QLines(Guid id) => Ok(_service.LoadLines(id));
    [HttpPost("crm/deal/savefull")]
    public IActionResult SaveFull([FromBody] JsonElement body)
    {
        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var header = JsonSerializer.Deserialize<BizSaCrmDealRow>(body.GetProperty("header").GetRawText(), opts) ?? new();
        List<BizSaCrmDealLineRow>? lines = null;
        if (body.TryGetProperty("lines", out var el) && el.ValueKind == JsonValueKind.Array)
            lines = JsonSerializer.Deserialize<List<BizSaCrmDealLineRow>>(el.GetRawText(), opts);
        return Ok(_service.SaveFull(header, lines));
    }
}
