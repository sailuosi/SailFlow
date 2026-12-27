using System;
using sailflow.hosting;

namespace sailflow.data.Storage;

/// <summary>仓储无 Client 时的 UTC 回落。公开时钟实现在 runtime。</summary>
internal sealed class StorageUtcSailClock : ISailClock
{
    public static StorageUtcSailClock Instance { get; } = new();

    public DateTime Now => DateTime.UtcNow;
}
