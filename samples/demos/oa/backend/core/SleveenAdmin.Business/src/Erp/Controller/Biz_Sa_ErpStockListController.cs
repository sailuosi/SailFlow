using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Erp.Service;
namespace SleveenAdmin.Business.Erp.Controller;
[Route("biz/saerpstocklist")]
public class BizSaErpStockListController : BizControllerBase<BizSaErpStockRow>
{
    private readonly BizSaErpStockService _service;
    public BizSaErpStockListController(BizSaErpStockService service) => _service = service;
    protected override BizServiceBase<BizSaErpStockRow> Service => _service;
    public override string BizName => "Biz_Sa_ErpStockList";
    [HttpPost("erp/stock/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("erp/stock/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
}
