using System;

namespace sailflow.hosting;

/// <summary>
/// 主方言：起步插槽为「数据库工厂」「事件」「时钟」。禁止业务向本类型无限继承；扩展用 Register/Mount。
/// </summary>
public sealed class SailDialect
{
    private readonly SailClient _client;

    /// <summary>
    /// 初始化 SailDialect 的新实例。
    /// </summary>
    public SailDialect(SailClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <summary>
    /// 获取或设置 Client。
    /// </summary>
    public SailClient Client => _client;

    /// <summary>插槽：数据库工厂。</summary>
    public SailDBFactory DbFactory { get; private set; }

    /// <summary>插槽：事件。</summary>
    public ISailEventHub Event { get; private set; }

    /// <summary>插槽：当前时间。未挂载时由 <see cref="SailClient.EnsurePorts"/> 落默认 UTC。</summary>
    public ISailClock Clock { get; private set; }

    /// <summary>
    /// MountDbFactory。
    /// </summary>
    public void MountDbFactory(SailDBFactory factory)
    {
        DbFactory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    /// <summary>
    /// MountEvent。
    /// </summary>
    public void MountEvent(ISailEventHub eventHub)
    {
        Event = eventHub ?? throw new ArgumentNullException(nameof(eventHub));
    }

    /// <summary>
    /// RegisterDbFactory。
    /// </summary>
    public void RegisterDbFactory(SailDBFactory factory) => MountDbFactory(factory);

    /// <summary>
    /// RegisterEvent。
    /// </summary>
    public void RegisterEvent(ISailEventHub eventHub) => MountEvent(eventHub);

    /// <summary>
    /// MountClock。
    /// </summary>
    public void MountClock(ISailClock clock)
    {
        Clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// RegisterClock。
    /// </summary>
    public void RegisterClock(ISailClock clock) => MountClock(clock);
}
