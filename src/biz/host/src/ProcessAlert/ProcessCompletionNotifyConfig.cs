using System;
using System.Collections.Generic;
using System.Linq;

namespace sailflow.biz.ProcessAlert;

/// <summary>办结通知配置（来自 <c>sf:processAlert</c>）。</summary>
public sealed class ProcessCompletionNotifyConfig
{
    public bool NotifyStarterOnEnd { get; set; }

    public bool NotifyHandlersOnEnd { get; set; }

    /// <summary>自定义用户 Id（已 trim、去重）。</summary>
    public IReadOnlyList<string> CustomUserIds { get; set; } = Array.Empty<string>();

    public IReadOnlyList<ProcessCompletionNotifyChannel> Channels { get; set; } =
        Array.Empty<ProcessCompletionNotifyChannel>();

    public string? SubjectTemplate { get; set; }

    public string? BodyTemplate { get; set; }

    /// <summary>任一收件开关或自定义非空即启用。</summary>
    public bool IsEnabled =>
        NotifyStarterOnEnd
        || NotifyHandlersOnEnd
        || (CustomUserIds != null && CustomUserIds.Any(id => !string.IsNullOrWhiteSpace(id)));

    /// <summary>启用且未配通道时回落 message。</summary>
    public IReadOnlyList<ProcessCompletionNotifyChannel> EffectiveChannels
    {
        get
        {
            if (Channels != null && Channels.Count > 0)
                return Channels;
            return IsEnabled
                ? new[] { new ProcessCompletionNotifyChannel(ProcessCompletionNotifyChannel.Message) }
                : Array.Empty<ProcessCompletionNotifyChannel>();
        }
    }
}
