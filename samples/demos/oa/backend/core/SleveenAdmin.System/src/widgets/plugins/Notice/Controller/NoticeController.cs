using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SleveenAdmin.Foundation.AspNet;
using SleveenAdmin.System.Notice.Dtos;
using SleveenAdmin.System.Notice.Service;

namespace SleveenAdmin.System.Notice.Controller;

[Authorize]
[ApiController]
[Route("api/sysNotice")]
public class NoticeController : ControllerBase
{
    private readonly NoticeService _service;

    public NoticeController(NoticeService service) => _service = service;

    [HttpGet("my/page")]
    [ApiResult]
    public IActionResult MyPage([FromQuery] MyNoticeQuery query) => Ok(_service.GetMyPage(query));

    [HttpGet("my/recent")]
    [ApiResult]
    public IActionResult Recent([FromQuery] int take = 8) => Ok(_service.GetMyRecent(take));

    [HttpGet("my/unread-count")]
    [ApiResult]
    public IActionResult UnreadCount() => Ok(new { count = _service.GetUnreadCount() });

    [HttpPost("{id:guid}/read")]
    [ApiResult]
    public IActionResult MarkRead(Guid id)
    {
        _service.MarkRead(id);
        return Ok();
    }

    [HttpPost("my/read-all")]
    [ApiResult]
    public IActionResult MarkAllRead()
    {
        _service.MarkAllRead();
        return Ok();
    }
}
