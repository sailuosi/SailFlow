using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmleadlist")]
public class BizSaCrmLeadListController : BizControllerBase<BizSaCrmLeadRow>
{
    private readonly BizSaCrmLeadService _service;
    public BizSaCrmLeadListController(BizSaCrmLeadService service) => _service = service;
    protected override BizServiceBase<BizSaCrmLeadRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmLeadList";
    [HttpPost("crm/lead/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/lead/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/lead/save")] public IActionResult Save([FromBody] List<BizSaCrmLeadRow> rows) => SaveCore(rows);
    [HttpPost("crm/lead/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpPost("simplelist")] public IActionResult SimpleList() => Ok(_service.SimpleList());
    [HttpPost("crm/lead/convert")]
    public IActionResult Convert([FromBody] JsonElement body)
    {
        if (!body.TryGetProperty("leadId", out var idEl) || !Guid.TryParse(idEl.ToString(), out var id))
            return BadRequest(new { message = "leadId required" });
        var ownerId = body.TryGetProperty("ownerId", out var o) ? o.GetString() ?? "" : "";
        var ownerName = body.TryGetProperty("ownerName", out var n) ? n.GetString() ?? "" : "";
        var createContact = !body.TryGetProperty("createContact", out var c) || c.ValueKind != JsonValueKind.False;
        var (acc, err) = _service.ConvertToAccount(id, ownerId, ownerName, createContact);
        return err != null ? BadRequest(new { message = err }) : Ok(acc);
    }
}
