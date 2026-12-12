using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.Business.Crm.Service;
namespace SleveenAdmin.Business.Crm.Controller;
[Route("biz/sacrmfollowlist")]
public class BizSaCrmFollowListController : BizControllerBase<BizSaCrmFollowRow>
{
    private readonly BizSaCrmFollowService _service;
    public BizSaCrmFollowListController(BizSaCrmFollowService service) => _service = service;
    protected override BizServiceBase<BizSaCrmFollowRow> Service => _service;
    public override string BizName => "Biz_Sa_CrmFollowList";
    [HttpPost("crm/follow/qlist")] public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);
    [HttpGet("crm/follow/qone/{id:guid}")] public IActionResult QOne(Guid id) => QOneCore(id);
    [HttpPost("crm/follow/save")] public IActionResult Save([FromBody] List<BizSaCrmFollowRow> rows) => SaveCore(rows);
    [HttpPost("crm/follow/rmbyids")] public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

}
