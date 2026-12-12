using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Erp.Service;

namespace SleveenAdmin.Business.Erp.Controller;

[Route("biz/saerpsolist")]
public class BizSaErpSoListController : BizControllerBase<BizSaErpSoRow>
{
    private readonly BizSaErpSoService _service;
    private readonly BizSaErpSoLineService _lines;
    public BizSaErpSoListController(BizSaErpSoService service, BizSaErpSoLineService lines)
    {
        _service = service;
        _lines = lines;
    }
    protected override BizServiceBase<BizSaErpSoRow> Service => _service;
    public override string BizName => "Biz_Sa_ErpSoList";

    [HttpPost("erp/so/qlist")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("erp/so/qone/{id:guid}")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("erp/so/save")]
    public IActionResult Save([FromBody] List<BizSaErpSoRow> rows) => SaveCore(rows);

    [HttpPost("erp/so/rmbyids")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpGet("erp/so/qlines/{id:guid}")]
    [HttpGet("qlines/{id:guid}")]
    public IActionResult QLines(Guid id) => Ok(_service.LoadLines(id));

    [HttpPost("qlines")]
    public IActionResult QLinesPost([FromBody] JsonElement body)
    {
        var id = ReadHeaderId(body);
        return id == Guid.Empty ? Ok(Array.Empty<BizSaErpSoLineRow>()) : Ok(_service.LoadLines(id));
    }

    [HttpPost("savefull")]
    [HttpPost("erp/so/savefull")]
    public IActionResult SaveFull([FromBody] JsonElement body)
    {
        var header = System.Text.Json.JsonSerializer.Deserialize<BizSaErpSoRow>(body.GetProperty("header").GetRawText(),
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        List<BizSaErpSoLineRow>? lines = null;
        if (body.TryGetProperty("lines", out var linesEl) && linesEl.ValueKind == JsonValueKind.Array)
            lines = System.Text.Json.JsonSerializer.Deserialize<List<BizSaErpSoLineRow>>(linesEl.GetRawText(),
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return Ok(_service.SaveFull(header, lines));
    }

    [HttpPost("enableout")]
    [HttpPost("erp/so/enableout")]
    public IActionResult EnableOut([FromBody] BizQueryInput input) => Ok(_service.EnableOut(input ?? new BizQueryInput()));

    [HttpPost("enablereturn")]
    public IActionResult EnableReturn([FromBody] BizQueryInput input) => Ok(_service.EnableReturn(input ?? new BizQueryInput()));

    static Guid ReadHeaderId(JsonElement body)
    {
        foreach (var name in new[] { "headerOID", "HeaderOID", "id", "billId" })
        {
            if (body.ValueKind == JsonValueKind.Object && body.TryGetProperty(name, out var el)
                && Guid.TryParse(el.ToString(), out var g))
                return g;
        }
        return Guid.Empty;
    }
}
