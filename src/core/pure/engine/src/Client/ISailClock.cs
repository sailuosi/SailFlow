using System;

namespace sailflow.hosting;

/// <summary>
/// 引擎当前时间源。默认 UTC；宿主可重写为本地时间。
/// </summary>
public interface ISailClock
{
    /// <summary>当前时间。</summary>
    DateTime Now { get; }
}
