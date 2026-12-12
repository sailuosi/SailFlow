using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmreceiptplanlist")]
public class BizSaCrmReceiptPlanListController : BizControllerBase<BizSaCrmReceiptPlanRow>
{
    private readonly BizSaCrmReceiptPlanService _service;
    public BizSaCrmReceiptPlanListController(BizSaCrmReceiptPlanService service) => _service = service;
    protected override BizServiceBase<BizSaCrmReceiptPlanRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmReceiptPlanList";
    [HttpPost("crm/plan/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/plan/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/plan/save")] public IActionResult Save([FromBody] List<BizSaCrmReceiptPlanRow> rows) => SaveCore(rows);
    [HttpPost("crm/plan/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

}
