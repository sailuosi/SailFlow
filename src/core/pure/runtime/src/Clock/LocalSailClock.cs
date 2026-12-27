using System;
using sailflow.hosting;

namespace sailflow.runtime;

/// <summary>本地时钟：<see cref="DateTime.Now"/>。</summary>
public sealed class LocalSailClock : ISailClock
{
    /// <summary>共享实例。</summary>
    public static LocalSailClock Instance { get; } = new();

    /// <inheritdoc />
    public DateTime Now => DateTime.Now;
}
