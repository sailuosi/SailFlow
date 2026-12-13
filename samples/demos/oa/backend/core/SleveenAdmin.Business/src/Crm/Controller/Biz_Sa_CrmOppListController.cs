using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmopplist")]
public class BizSaCrmOppListController : BizControllerBase<BizSaCrmOppRow>
{
    private readonly BizSaCrmOppService _service;
    public BizSaCrmOppListController(BizSaCrmOppService service) => _service = service;
    protected override BizServiceBase<BizSaCrmOppRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmOppList";
    [HttpPost("crm/opp/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/opp/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/opp/save")] public IActionResult Save([FromBody] List<BizSaCrmOppRow> rows) => SaveCore(rows);
    [HttpPost("crm/opp/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpPost("simplelist")] public IActionResult SimpleList() => Ok(_service.SimpleList());
    [HttpGet("crm/opp/qlines/{id:guid}")]
    public IActionResult QLines(Guid id) => Ok(_service.LoadLines(id));
    [HttpPost("crm/opp/savefull")]
    public IActionResult SaveFull([FromBody] JsonElement body)
    {
        var header = body.TryGetProperty("header", out var h)
            ? JsonSerializer.Deserialize<BizSaCrmOppRow>(h.GetRawText(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            : JsonSerializer.Deserialize<BizSaCrmOppRow>(body.GetRawText(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (header == null) return BadRequest(new { message = "header required" });
        List<BizSaCrmOppLineRow>? lines = null;
        if (body.TryGetProperty("lines", out var l))
            lines = JsonSerializer.Deserialize<List<BizSaCrmOppLineRow>>(l.GetRawText(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return Ok(_service.SaveFull(header, lines));
    }
    [HttpPost("crm/opp/end")]
    public IActionResult End([FromBody] JsonElement body)
    {
        if (!body.TryGetProperty("oppId", out var idEl) || !Guid.TryParse(idEl.ToString(), out var id))
            return BadRequest(new { message = "oppId required" });
        var endStatus = body.TryGetProperty("endStatus", out var s) && s.TryGetInt32(out var v) ? v : CrmBizTypes.EndWin;
        var endRemark = body.TryGetProperty("endRemark", out var r) ? r.GetString() : null;
        var row = _service.EndOpp(id, endStatus, endRemark);
        return row == null ? BadRequest(new { message = "not found" }) : Ok(row);
    }
}
