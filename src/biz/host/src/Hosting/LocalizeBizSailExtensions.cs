using System;
using sailflow.hosting;
using sailflow.hub.Hosting;
using sailflow.hub.Localize;

namespace sailflow.biz.Hosting;

/// <summary>
/// 业务组合：启用 JSON 本地化（转发 UseLocalize）。
/// </summary>
public static class LocalizeBizSailExtensions
{
    /// <summary>
    /// 默认中文；语言也可用 Builder.<c>UseLang</c> 显式配置。
    /// </summary>
    public static ISailCollection UseBizLocalize(this ISailCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.UseLocalize();
    }

    /// <summary>
    /// 一次调用完成 JSON 文案登记并设置语言。
    /// </summary>
    public static ISailCollection UseBizLocalize(this ISailCollection services, LangTypeEnum lang)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.UseLocalize();
        services.UseLang(lang);
        return services;
    }
}
