using System;
using System.Collections.Generic;
using sailflow.events;

namespace sailflow.biz.ProcessAlert;

/// <summary>
/// BestEffort 入队载荷（纯 DTO，不含 <c>Kit</c>）。
/// </summary>
public sealed class ProcessCompletionNotifyPayload
{
    public EventFireTypeEnum EventType { get; set; }

    public string ProcessInstanceId { get; set; } = "";

    public string ProcessId { get; set; } = "";

    public string? ProcessCode { get; set; }

    public string? Version { get; set; }

    public string? ProcessName { get; set; }

    public string? Title { get; set; }

    public string? BizType { get; set; }

    public string? BizChannel { get; set; }

    public string? BizPK { get; set; }

    public string? BizCode { get; set; }

    public string? BizName { get; set; }

    public string? StarterId { get; set; }

    public string? StarterName { get; set; }

    public string? EndedUserId { get; set; }

    public string? EndedUserName { get; set; }

    public DateTime? EndedAt { get; set; }

    public string Subject { get; set; } = "";

    public string Body { get; set; } = "";

    public IReadOnlyList<ProcessCompletionNotifyPerson> Recipients { get; set; } =
        Array.Empty<ProcessCompletionNotifyPerson>();

    public IReadOnlyList<ProcessCompletionNotifyChannel> Channels { get; set; } =
        Array.Empty<ProcessCompletionNotifyChannel>();

    public ProcessCompletionNotifyConfig Config { get; set; } = new();
}
