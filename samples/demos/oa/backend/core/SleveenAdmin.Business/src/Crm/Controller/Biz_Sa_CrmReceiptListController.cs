using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmreceiptlist")]
public class BizSaCrmReceiptListController : BizControllerBase<BizSaCrmReceiptRow>
{
    private readonly BizSaCrmReceiptService _service;
    public BizSaCrmReceiptListController(BizSaCrmReceiptService service) => _service = service;
    protected override BizServiceBase<BizSaCrmReceiptRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmReceiptList";
    [HttpPost("crm/receipt/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/receipt/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/receipt/save")] public IActionResult Save([FromBody] List<BizSaCrmReceiptRow> rows) => SaveCore(rows);
    [HttpPost("crm/receipt/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);
}
