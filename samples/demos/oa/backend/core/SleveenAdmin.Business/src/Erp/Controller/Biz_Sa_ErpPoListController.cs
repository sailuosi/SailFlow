using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Erp.Service;

namespace SleveenAdmin.Business.Erp.Controller;

[Route("biz/saerppolist")]
public class BizSaErpPoListController : BizControllerBase<BizSaErpPoRow>
{
    private readonly BizSaErpPoService _service;
    private readonly BizSaErpPoLineService _lines;
    public BizSaErpPoListController(BizSaErpPoService service, BizSaErpPoLineService lines)
    {
        _service = service;
        _lines = lines;
    }
    protected override BizServiceBase<BizSaErpPoRow> Service => _service;
    public override string BizName => "Biz_Sa_ErpPoList";

    [HttpPost("erp/po/qlist")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("erp/po/qone/{id:guid}")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("erp/po/save")]
    public IActionResult Save([FromBody] List<BizSaErpPoRow> rows) => SaveCore(rows);

    [HttpPost("erp/po/rmbyids")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpGet("erp/po/qlines/{id:guid}")]
    [HttpGet("qlines/{id:guid}")]
    public IActionResult QLines(Guid id) => Ok(_service.LoadLines(id));

    [HttpPost("qlines")]
    public IActionResult QLinesPost([FromBody] JsonElement body)
    {
        var id = ReadHeaderId(body);
        return id == Guid.Empty ? Ok(Array.Empty<BizSaErpPoLineRow>()) : Ok(_service.LoadLines(id));
    }

    [HttpPost("savefull")]
    [HttpPost("erp/po/savefull")]
    public IActionResult SaveFull([FromBody] JsonElement body)
    {
        var header = System.Text.Json.JsonSerializer.Deserialize<BizSaErpPoRow>(body.GetProperty("header").GetRawText(),
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        List<BizSaErpPoLineRow>? lines = null;
        if (body.TryGetProperty("lines", out var linesEl) && linesEl.ValueKind == JsonValueKind.Array)
            lines = System.Text.Json.JsonSerializer.Deserialize<List<BizSaErpPoLineRow>>(linesEl.GetRawText(),
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return Ok(_service.SaveFull(header, lines));
    }

    [HttpPost("enablein")]
    [HttpPost("erp/po/enablein")]
    public IActionResult EnableIn([FromBody] BizQueryInput input) => Ok(_service.EnableIn(input ?? new BizQueryInput()));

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
