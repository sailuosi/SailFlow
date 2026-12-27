using System;

namespace sailflow.hosting;

/// <summary>
/// 始终读取当前方言时钟。仓储构造后即使重挂 <see cref="SailDialect.Clock"/> 也跟新实现。
/// </summary>
public sealed class DialectBoundSailClock : ISailClock
{
    private readonly SailClient _client;

    /// <summary>
    /// 初始化 DialectBoundSailClock 的新实例。
    /// </summary>
    public DialectBoundSailClock(SailClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public DateTime Now => (_client.Dialect?.Clock ?? EngineDefaultSailClock.Instance).Now;
}
