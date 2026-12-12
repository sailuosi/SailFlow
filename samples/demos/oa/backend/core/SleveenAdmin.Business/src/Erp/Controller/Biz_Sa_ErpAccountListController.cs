using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Business.Erp.Service;
using SleveenAdmin.Foundation.Biz;

namespace SleveenAdmin.Business.Erp.Controller;

[Route("biz/saerpaccountlist")]
public class BizSaErpAccountListController : BizControllerBase<BizSaErpAccountRow>
{
    private readonly BizSaErpAccountService _service;

    public BizSaErpAccountListController(BizSaErpAccountService service) => _service = service;

    protected override BizServiceBase<BizSaErpAccountRow> Service => _service;

    public override string BizName => "Biz_Sa_ErpAccountList";

    [HttpPost("erp/account/qlist")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("erp/account/qone/{id:guid}")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("erp/account/save")]
    public IActionResult Save([FromBody] List<BizSaErpAccountRow> rows) => SaveCore(rows);

    [HttpPost("erp/account/rmbyids")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpPost("simplelist")]
    public IActionResult SimpleList() => Ok(_service.SimpleList());
}
