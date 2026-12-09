using System;
using sailflow.hosting;
using sailflow.hooks;

namespace sailflow.biz.Hosting;

/// <summary>业务组合：转发 Hook 出站队列排空。</summary>
public static class BizHookOutboxSailExtensions
{
    /// <summary>在服务集合上启用出站队列排空。</summary>
    public static ISailCollection UseBizHookOutboxDrain(
        this ISailCollection services,
        Action<HookOutboxOptions> configure = null,
        bool autoStart = false) =>
        services.UseHookOutboxDrain(configure, autoStart);

    /// <summary>在 Builder 上启用出站队列排空。</summary>
    public static SailClientBuilder UseBizHookOutboxDrain(
        this SailClientBuilder builder,
        Action<HookOutboxOptions> configure = null,
        bool autoStart = false) =>
        builder.UseHookOutboxDrain(configure, autoStart);
}
