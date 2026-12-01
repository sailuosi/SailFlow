namespace sailflow.biz.ProcessAlert;

/// <summary>办结通知收件人来源。</summary>
public enum ProcessCompletionNotifyPersonSource
{
    Starter = 0,
    Handler = 1,
    Custom = 2
}

/// <summary>办结通知收件人。</summary>
public sealed class ProcessCompletionNotifyPerson
{
    public string UserId { get; set; } = "";

    public string? UserName { get; set; }

    public ProcessCompletionNotifyPersonSource Source { get; set; }
}
