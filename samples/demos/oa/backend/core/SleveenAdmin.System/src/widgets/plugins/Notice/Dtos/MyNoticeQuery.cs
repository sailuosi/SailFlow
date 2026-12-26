using SleveenAdmin.Foundation.Models;

namespace SleveenAdmin.System.Notice.Dtos;

public sealed class MyNoticeQuery : PageQuery
{
    public string? Category { get; set; }

    public bool UnreadOnly { get; set; }
}
