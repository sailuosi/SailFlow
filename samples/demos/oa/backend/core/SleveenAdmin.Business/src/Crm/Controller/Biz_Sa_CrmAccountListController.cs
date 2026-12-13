using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmaccountlist")]
public class BizSaCrmAccountListController : BizControllerBase<BizSaCrmAccountRow>
{
    private readonly BizSaCrmAccountService _service;
    public BizSaCrmAccountListController(BizSaCrmAccountService service) => _service = service;
    protected override BizServiceBase<BizSaCrmAccountRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmAccountList";
    [HttpPost("crm/account/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpPost("sh/account")]
    public IActionResult Selector([FromBody] JsonElement body)
    {
        var keyword = body.TryGetProperty("keyword", out var k) ? k.GetString()
            : body.TryGetProperty("txt", out var t) ? t.GetString()
            : body.TryGetProperty("Keyword", out var K) ? K.GetString() : null;
        var top = 50;
        if (body.TryGetProperty("top", out var topEl) && topEl.TryGetInt32(out var n)) top = n;
        return Ok(_service.LoadSelector(keyword, top));
    }
    [HttpGet("crm/account/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/account/save")] public IActionResult Save([FromBody] List<BizSaCrmAccountRow> rows) => SaveCore(rows);
    [HttpPost("crm/account/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
    [HttpPost("simplelist")] public IActionResult SimpleList() => Ok(_service.SimpleList());
    [HttpPost("crm/account/claim")]
    public IActionResult Claim([FromBody] JsonElement body)
    {
        if (!body.TryGetProperty("accountId", out var idEl) || !Guid.TryParse(idEl.ToString(), out var id))
            return BadRequest(new { message = "accountId required" });
        var ownerId = body.TryGetProperty("ownerId", out var o) ? o.GetString() ?? "" : "";
        var ownerName = body.TryGetProperty("ownerName", out var n) ? n.GetString() ?? "" : "";
        var (row, err) = _service.Claim(id, ownerId, ownerName);
        return err != null ? BadRequest(new { message = err }) : Ok(row);
    }
    [HttpPost("crm/account/release")]
    public IActionResult Release([FromBody] JsonElement body)
    {
        if (!body.TryGetProperty("accountId", out var idEl) || !Guid.TryParse(idEl.ToString(), out var id))
            return BadRequest(new { message = "accountId required" });
        var row = _service.Release(id);
        return row == null ? BadRequest(new { message = "cannot release (locked or missing)" }) : Ok(row);
    }
    [HttpPost("crm/account/lock")]
    public IActionResult Lock([FromBody] JsonElement body)
    {
        if (!body.TryGetProperty("accountId", out var idEl) || !Guid.TryParse(idEl.ToString(), out var id))
            return BadRequest(new { message = "accountId required" });
        var locked = body.TryGetProperty("locked", out var l) && (l.ValueKind == JsonValueKind.True || (l.TryGetInt32(out var li) && li == 1));
        var ownerId = body.TryGetProperty("ownerId", out var o) ? o.GetString() ?? "" : "";
        var (row, err) = _service.Lock(id, locked, ownerId);
        return err != null ? BadRequest(new { message = err }) : Ok(row);
    }
    [HttpPost("crm/account/transfer")]
    public IActionResult Transfer([FromBody] JsonElement body)
    {
        if (!body.TryGetProperty("accountId", out var idEl) || !Guid.TryParse(idEl.ToString(), out var id))
            return BadRequest(new { message = "accountId required" });
        var ownerId = body.TryGetProperty("ownerId", out var o) ? o.GetString() ?? "" : "";
        var ownerName = body.TryGetProperty("ownerName", out var n) ? n.GetString() ?? "" : "";
        var row = _service.Transfer(id, ownerId, ownerName);
        return row == null ? BadRequest(new { message = "transfer failed" }) : Ok(row);
    }
    [HttpPost("crm/account/dealstatus")]
    public IActionResult DealStatus([FromBody] JsonElement body)
    {
        if (!body.TryGetProperty("accountId", out var idEl) || !Guid.TryParse(idEl.ToString(), out var id))
            return BadRequest(new { message = "accountId required" });
        var status = body.TryGetProperty("dealStatus", out var s) && s.TryGetInt32(out var v) ? v : 1;
        var row = _service.SetDealStatus(id, status);
        return row == null ? BadRequest(new { message = "not found" }) : Ok(row);
    }
}
