using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Business.Erp.Service;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Controller;

[Route("biz/saerpcategorylist")]
public class BizSaErpCategoryListController : BizControllerBase<BizSaErpCategoryRow>
{
    private readonly BizSaErpCategoryService _service;

    public BizSaErpCategoryListController(BizSaErpCategoryService service) => _service = service;

    protected override BizServiceBase<BizSaErpCategoryRow> Service => _service;

    public override string BizName => "Biz_Sa_ErpCategoryList";

    [HttpPost("erp/category/qlist")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("erp/category/qone/{id:guid}")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("erp/category/save")]
    public IActionResult Save([FromBody] List<BizSaErpCategoryRow> rows) => SaveCore(rows);

    [HttpPost("erp/category/rmbyids")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpPost("simplelist")]
    public IActionResult SimpleList() => Ok(_service.SimpleList());
}
