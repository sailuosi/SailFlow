using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Erp.Service;

namespace SleveenAdmin.Business.Erp.Controller;

[Route("biz/saerppaylist")]
public class BizSaErpPayListController : BizControllerBase<BizSaErpPayRow>
{
    private readonly BizSaErpPayService _service;
    private readonly BizSaErpPayLineService _lines;
    public BizSaErpPayListController(BizSaErpPayService service, BizSaErpPayLineService lines)
    {
        _service = service;
        _lines = lines;
    }
    protected override BizServiceBase<BizSaErpPayRow> Service => _service;
    public override string BizName => "Biz_Sa_ErpPayList";

    [HttpPost("erp/pay/qlist")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("erp/pay/qone/{id:guid}")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("erp/pay/save")]
    public IActionResult Save([FromBody] List<BizSaErpPayRow> rows) => SaveCore(rows);

    [HttpPost("erp/pay/rmbyids")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpGet("erp/pay/qlines/{id:guid}")]
    public IActionResult QLines(Guid id) => Ok(_service.LoadLines(id));

    [HttpPost("erp/pay/savefull")]
    public IActionResult SaveFull([FromBody] JsonElement body)
    {
        var header = System.Text.Json.JsonSerializer.Deserialize<BizSaErpPayRow>(body.GetProperty("header").GetRawText(),
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        List<BizSaErpPayLineRow>? lines = null;
        if (body.TryGetProperty("lines", out var linesEl) && linesEl.ValueKind == JsonValueKind.Array)
            lines = System.Text.Json.JsonSerializer.Deserialize<List<BizSaErpPayLineRow>>(linesEl.GetRawText(),
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return Ok(_service.SaveFull(header, lines));
    }

}
