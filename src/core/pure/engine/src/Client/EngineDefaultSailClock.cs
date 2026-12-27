using System;

namespace sailflow.hosting;

/// <summary>
/// 引擎骨架缺省时钟。公开 UTC / 本地实现在 runtime；此处只保证 <see cref="SailClient.EnsurePorts"/> 能挂上 UTC。
/// </summary>
internal sealed class EngineDefaultSailClock : ISailClock
{
    public static EngineDefaultSailClock Instance { get; } = new();

    public DateTime Now => DateTime.UtcNow;
}
