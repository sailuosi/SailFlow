using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Business.Erp.Service;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Controller;

[Route("biz/saerpvendorlist")]
public class BizSaErpVendorListController : BizControllerBase<BizSaErpVendorRow>
{
    private readonly BizSaErpVendorService _service;

    public BizSaErpVendorListController(BizSaErpVendorService service) => _service = service;

    protected override BizServiceBase<BizSaErpVendorRow> Service => _service;

    public override string BizName => "Biz_Sa_ErpVendorList";

    [HttpPost("erp/vendor/qlist")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("erp/vendor/qone/{id:guid}")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("erp/vendor/save")]
    public IActionResult Save([FromBody] List<BizSaErpVendorRow> rows) => SaveCore(rows);

    [HttpPost("erp/vendor/rmbyids")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpPost("simplelist")]
    public IActionResult SimpleList() => Ok(_service.SimpleList());
}
