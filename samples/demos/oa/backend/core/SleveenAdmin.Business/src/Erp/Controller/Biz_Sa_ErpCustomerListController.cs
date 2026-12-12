using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Business.Erp.Service;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Controller;

[Route("biz/saerpcustomerlist")]
public class BizSaErpCustomerListController : BizControllerBase<BizSaErpCustomerRow>
{
    private readonly BizSaErpCustomerService _service;

    public BizSaErpCustomerListController(BizSaErpCustomerService service) => _service = service;

    protected override BizServiceBase<BizSaErpCustomerRow> Service => _service;

    public override string BizName => "Biz_Sa_ErpCustomerList";

    [HttpPost("erp/customer/qlist")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("erp/customer/qone/{id:guid}")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("erp/customer/save")]
    public IActionResult Save([FromBody] List<BizSaErpCustomerRow> rows) => SaveCore(rows);

    [HttpPost("erp/customer/rmbyids")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpPost("simplelist")]
    public IActionResult SimpleList() => Ok(_service.SimpleList());
}
