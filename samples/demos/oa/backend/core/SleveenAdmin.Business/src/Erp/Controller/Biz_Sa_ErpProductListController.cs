using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Business.Erp.Service;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Controller;

[Route("biz/saerpproductlist")]
public class BizSaErpProductListController : BizControllerBase<BizSaErpProductRow>
{
    private readonly BizSaErpProductService _service;

    public BizSaErpProductListController(BizSaErpProductService service) => _service = service;

    protected override BizServiceBase<BizSaErpProductRow> Service => _service;

    public override string BizName => "Biz_Sa_ErpProductList";

    [HttpPost("erp/product/qlist")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("erp/product/qone/{id:guid}")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("erp/product/save")]
    public IActionResult Save([FromBody] List<BizSaErpProductRow> rows) => SaveCore(rows);

    [HttpPost("erp/product/rmbyids")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpPost("simplelist")]
    public IActionResult SimpleList() => Ok(_service.SimpleList());
}
