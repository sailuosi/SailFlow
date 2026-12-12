using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Erp.Service;

namespace SleveenAdmin.Business.Erp.Controller;

[Route("biz/saerpprlist")]
public class BizSaErpPrListController : BizControllerBase<BizSaErpPrRow>
{
    private readonly BizSaErpPrService _service;
    private readonly BizSaErpPrLineService _lines;
    public BizSaErpPrListController(BizSaErpPrService service, BizSaErpPrLineService lines)
    {
        _service = service;
        _lines = lines;
    }
    protected override BizServiceBase<BizSaErpPrRow> Service => _service;
    public override string BizName => "Biz_Sa_ErpPrList";

    [HttpPost("erp/pr/qlist")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("erp/pr/qone/{id:guid}")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("erp/pr/save")]
    public IActionResult Save([FromBody] List<BizSaErpPrRow> rows) => SaveCore(rows);

    [HttpPost("erp/pr/rmbyids")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpGet("erp/pr/qlines/{id:guid}")]
    public IActionResult QLines(Guid id) => Ok(_service.LoadLines(id));

    [HttpPost("erp/pr/savefull")]
    public IActionResult SaveFull([FromBody] JsonElement body)
    {
        var header = System.Text.Json.JsonSerializer.Deserialize<BizSaErpPrRow>(body.GetProperty("header").GetRawText(),
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        List<BizSaErpPrLineRow>? lines = null;
        if (body.TryGetProperty("lines", out var linesEl) && linesEl.ValueKind == JsonValueKind.Array)
            lines = System.Text.Json.JsonSerializer.Deserialize<List<BizSaErpPrLineRow>>(linesEl.GetRawText(),
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return Ok(_service.SaveFull(header, lines));
    }

}
