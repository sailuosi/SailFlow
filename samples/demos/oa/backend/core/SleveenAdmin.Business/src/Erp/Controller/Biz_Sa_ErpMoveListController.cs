using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Erp.Service;

namespace SleveenAdmin.Business.Erp.Controller;

[Route("biz/saerpmovelist")]
public class BizSaErpMoveListController : BizControllerBase<BizSaErpMoveRow>
{
    private readonly BizSaErpMoveService _service;
    private readonly BizSaErpMoveLineService _lines;
    public BizSaErpMoveListController(BizSaErpMoveService service, BizSaErpMoveLineService lines)
    {
        _service = service;
        _lines = lines;
    }
    protected override BizServiceBase<BizSaErpMoveRow> Service => _service;
    public override string BizName => "Biz_Sa_ErpMoveList";

    [HttpPost("erp/move/qlist")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("erp/move/qone/{id:guid}")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("erp/move/save")]
    public IActionResult Save([FromBody] List<BizSaErpMoveRow> rows) => SaveCore(rows);

    [HttpPost("erp/move/rmbyids")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpGet("erp/move/qlines/{id:guid}")]
    public IActionResult QLines(Guid id) => Ok(_service.LoadLines(id));

    [HttpPost("erp/move/savefull")]
    public IActionResult SaveFull([FromBody] JsonElement body)
    {
        var header = System.Text.Json.JsonSerializer.Deserialize<BizSaErpMoveRow>(body.GetProperty("header").GetRawText(),
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        List<BizSaErpMoveLineRow>? lines = null;
        if (body.TryGetProperty("lines", out var linesEl) && linesEl.ValueKind == JsonValueKind.Array)
            lines = System.Text.Json.JsonSerializer.Deserialize<List<BizSaErpMoveLineRow>>(linesEl.GetRawText(),
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return Ok(_service.SaveFull(header, lines));
    }

}
