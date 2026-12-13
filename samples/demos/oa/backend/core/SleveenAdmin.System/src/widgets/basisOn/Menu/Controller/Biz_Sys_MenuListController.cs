using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.Auth;
using SleveenAdmin.Foundation.Biz;
using SleveenAdmin.System.Menu.Service;

namespace SleveenAdmin.System.Menu.Controller;

[Authorize]
[Route("biz/sysmenulist")]
public class BizSysMenuListController : BizControllerBase<BizSysMenuRow>
{
    private readonly BizSysMenuService _service;

    public BizSysMenuListController(BizSysMenuService service) => _service = service;

    protected override BizServiceBase<BizSysMenuRow> Service => _service;

    public override string BizName => "Biz_Sys_MenuList";

    [HttpPost("qlist")]
    [Permission("sysMenu:view")]
    public IActionResult QList([FromBody] BizQueryInput input) => QListCore(input);

    [HttpGet("qone/{id:guid}")]
    [Permission("sysMenu:view")]
    public IActionResult QOne(Guid id) => QOneCore(id);

    [HttpPost("save")]
    [Permission("sysMenu:edit")]
    public IActionResult Save([FromBody] List<BizSysMenuRow> rows) => SaveCore(rows);

    [HttpPost("rmbyids")]
    [Permission("sysMenu:edit")]
    public IActionResult Remove([FromBody] JsonElement para) => RemoveCore(para);

    [HttpPost("tree")]
    [Permission("sysMenu:view")]
    public IActionResult Tree() => Ok(_service.LoadTree());

    /// <summary>设为顶级菜单（清空 Sm_Pid）。入参：id 字符串数组，或 { id }。</summary>
    [HttpPost("set-top")]
    [Permission("sysMenu:edit")]
    public IActionResult SetTop([FromBody] JsonElement para)
    {
        var ids = ExtractIds(para);
        if (ids.Count == 0)
            return BadRequest("缺少菜单 id");

        var n = 0;
        foreach (var id in ids)
            n += _service.SetTopLevel(id);
        return Ok(new { affected = n });
    }
}
