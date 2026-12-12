using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Erp.Service;

namespace SleveenAdmin.Business.Erp.Controller;

[Route("biz/saerpchecklist")]
public class BizSaErpCheckListController : BizControllerBase<BizSaErpCheckRow>
{
    private readonly BizSaErpCheckService _service;
    private readonly BizSaErpCheckLineService _lines;
    public BizSaErpCheckListController(BizSaErpCheckService service, BizSaErpCheckLineService lines)
    {
        _service = service;
        _lines = lines;
    }
    protected override BizServiceBase<BizSaErpCheckRow> Service => _service;
    public override string BizName => "Biz_Sa_ErpCheckList";

    [HttpPost("erp/check/qlist")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("erp/check/qone/{id:guid}")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("erp/check/save")]
    public IActionResult Save([FromBody] List<BizSaErpCheckRow> rows) => SaveCore(rows);

    [HttpPost("erp/check/rmbyids")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpGet("erp/check/qlines/{id:guid}")]
    public IActionResult QLines(Guid id) => Ok(_service.LoadLines(id));

    [HttpPost("erp/check/savefull")]
    public IActionResult SaveFull([FromBody] JsonElement body)
    {
        var header = System.Text.Json.JsonSerializer.Deserialize<BizSaErpCheckRow>(body.GetProperty("header").GetRawText(),
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        List<BizSaErpCheckLineRow>? lines = null;
        if (body.TryGetProperty("lines", out var linesEl) && linesEl.ValueKind == JsonValueKind.Array)
            lines = System.Text.Json.JsonSerializer.Deserialize<List<BizSaErpCheckLineRow>>(linesEl.GetRawText(),
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return Ok(_service.SaveFull(header, lines));
    }

}
