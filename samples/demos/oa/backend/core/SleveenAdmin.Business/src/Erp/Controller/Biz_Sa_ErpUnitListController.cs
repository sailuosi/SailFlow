using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Business.Erp.Service;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Controller;

[Route("biz/saerpunitlist")]
public class BizSaErpUnitListController : BizControllerBase<BizSaErpUnitRow>
{
    private readonly BizSaErpUnitService _service;

    public BizSaErpUnitListController(BizSaErpUnitService service) => _service = service;

    protected override BizServiceBase<BizSaErpUnitRow> Service => _service;

    public override string BizName => "Biz_Sa_ErpUnitList";

    [HttpPost("erp/unit/qlist")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("erp/unit/qone/{id:guid}")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("erp/unit/save")]
    public IActionResult Save([FromBody] List<BizSaErpUnitRow> rows) => SaveCore(rows);

    [HttpPost("erp/unit/rmbyids")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpPost("simplelist")]
    public IActionResult SimpleList() => Ok(_service.SimpleList());
}
