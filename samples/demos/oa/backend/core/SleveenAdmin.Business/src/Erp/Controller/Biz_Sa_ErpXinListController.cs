using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Erp.Service;

namespace SleveenAdmin.Business.Erp.Controller;

[Route("biz/saerpxinlist")]
public class BizSaErpXinListController : BizControllerBase<BizSaErpXinRow>
{
    private readonly BizSaErpXinService _service;
    private readonly BizSaErpXinLineService _lines;
    public BizSaErpXinListController(BizSaErpXinService service, BizSaErpXinLineService lines)
    {
        _service = service;
        _lines = lines;
    }
    protected override BizServiceBase<BizSaErpXinRow> Service => _service;
    public override string BizName => "Biz_Sa_ErpXinList";

    [HttpPost("erp/xin/qlist")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("erp/xin/qone/{id:guid}")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("erp/xin/save")]
    public IActionResult Save([FromBody] List<BizSaErpXinRow> rows) => SaveCore(rows);

    [HttpPost("erp/xin/rmbyids")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpGet("erp/xin/qlines/{id:guid}")]
    public IActionResult QLines(Guid id) => Ok(_service.LoadLines(id));

    [HttpPost("erp/xin/savefull")]
    public IActionResult SaveFull([FromBody] JsonElement body)
    {
        var header = System.Text.Json.JsonSerializer.Deserialize<BizSaErpXinRow>(body.GetProperty("header").GetRawText(),
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        List<BizSaErpXinLineRow>? lines = null;
        if (body.TryGetProperty("lines", out var linesEl) && linesEl.ValueKind == JsonValueKind.Array)
            lines = System.Text.Json.JsonSerializer.Deserialize<List<BizSaErpXinLineRow>>(linesEl.GetRawText(),
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return Ok(_service.SaveFull(header, lines));
    }

}
