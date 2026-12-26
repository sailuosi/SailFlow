namespace SleveenAdmin.Foundation.Notice;

/// <summary>消息中心实时推送载荷（未读数由推送端按人填写）。</summary>
public sealed class InboxChangedNotice
{
    public Guid? Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Category { get; set; } = "notice";

    public string? Link { get; set; }

    public int BatchCount { get; set; } = 1;
}
