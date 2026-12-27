using System;
using sailflow.hosting;

namespace sailflow.runtime;

/// <summary>默认时钟：<see cref="DateTime.UtcNow"/>。</summary>
public sealed class UtcSailClock : ISailClock
{
    /// <summary>共享实例。</summary>
    public static UtcSailClock Instance { get; } = new();

    /// <inheritdoc />
    public DateTime Now => DateTime.UtcNow;
}
