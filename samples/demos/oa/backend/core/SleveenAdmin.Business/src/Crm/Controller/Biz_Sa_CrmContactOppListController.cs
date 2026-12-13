using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmcontactopplist")]
public class BizSaCrmContactOppListController : BizControllerBase<BizSaCrmContactOppRow>
{
    private readonly BizSaCrmContactOppService _service;
    public BizSaCrmContactOppListController(BizSaCrmContactOppService service) => _service = service;
    protected override BizServiceBase<BizSaCrmContactOppRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmContactOppList";
    [HttpPost("crm/contactopp/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/contactopp/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/contactopp/save")] public IActionResult Save([FromBody] List<BizSaCrmContactOppRow> rows) => SaveCore(rows);
    [HttpPost("crm/contactopp/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpGet("crm/contactopp/bycontact/{id:guid}")]
    public IActionResult ByContact(Guid id) => Ok(_service.ListByContact(id));
    [HttpGet("crm/contactopp/byopp/{id:guid}")]
    public IActionResult ByOpp(Guid id) => Ok(_service.ListByOpp(id));
    [HttpPost("crm/contactopp/link")]
    public IActionResult Link([FromBody] JsonElement body)
    {
        if (!body.TryGetProperty("contactOid", out var c) || !Guid.TryParse(c.ToString(), out var contactOid))
            return BadRequest(new { message = "contactOid required" });
        if (!body.TryGetProperty("oppOid", out var o) || !Guid.TryParse(o.ToString(), out var oppOid))
            return BadRequest(new { message = "oppOid required" });
        var row = _service.Link(contactOid, oppOid);
        return row == null ? BadRequest(new { message = "already linked" }) : Ok(row);
    }
    [HttpPost("crm/contactopp/unlink")]
    public IActionResult Unlink([FromBody] JsonElement body)
    {
        if (!body.TryGetProperty("contactOid", out var c) || !Guid.TryParse(c.ToString(), out var contactOid))
            return BadRequest(new { message = "contactOid required" });
        if (!body.TryGetProperty("oppOid", out var o) || !Guid.TryParse(o.ToString(), out var oppOid))
            return BadRequest(new { message = "oppOid required" });
        return _service.Unlink(contactOid, oppOid) ? Ok(new { ok = true }) : BadRequest(new { message = "not found" });
    }
}
