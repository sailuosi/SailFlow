using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Erp.Service;
namespace SleveenAdmin.Business.Erp.Controller;
[Route("biz/saerpstockrecordlist")]
public class BizSaErpStockRecordListController : BizControllerBase<BizSaErpStockRecordRow>
{
    private readonly BizSaErpStockRecordService _service;
    public BizSaErpStockRecordListController(BizSaErpStockRecordService service) => _service = service;
    protected override BizServiceBase<BizSaErpStockRecordRow> Service => _service;
    public override string BizName => "Biz_Sa_ErpStockRecordList";
    [HttpPost("erp/stockrecord/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("erp/stockrecord/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
}
