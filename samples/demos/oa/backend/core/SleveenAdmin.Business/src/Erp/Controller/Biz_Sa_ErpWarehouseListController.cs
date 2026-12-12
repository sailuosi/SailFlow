using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Business.Erp.Service;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Controller;

[Route("biz/saerpwarehouselist")]
public class BizSaErpWarehouseListController : BizControllerBase<BizSaErpWarehouseRow>
{
    private readonly BizSaErpWarehouseService _service;

    public BizSaErpWarehouseListController(BizSaErpWarehouseService service) => _service = service;

    protected override BizServiceBase<BizSaErpWarehouseRow> Service => _service;

    public override string BizName => "Biz_Sa_ErpWarehouseList";

    [HttpPost("erp/warehouse/qlist")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("erp/warehouse/qone/{id:guid}")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("erp/warehouse/save")]
    public IActionResult Save([FromBody] List<BizSaErpWarehouseRow> rows) => SaveCore(rows);

    [HttpPost("erp/warehouse/rmbyids")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpPost("simplelist")]
    public IActionResult SimpleList() => Ok(_service.SimpleList());
}
