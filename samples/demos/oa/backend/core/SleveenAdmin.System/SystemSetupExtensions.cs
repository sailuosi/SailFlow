using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SleveenAdmin.Foundation.Notice;
using SleveenAdmin.Foundation.Options;
using SleveenAdmin.System.Notice.Service;

namespace SleveenAdmin.System;

public static class SystemSetupExtensions
{
    public static IServiceCollection AddSleveenAdminSystem(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        services.Configure<OaAccessOptions>(configuration.GetSection(OaAccessOptions.SectionName));
        // FileStorage / Redis / Captcha 由宿主 AddMooProjectOptions 集中注册
        services.AddSleveenAdminSystemServices();
        services.AddSingleton<IInboxRealtimePush, InboxRealtimePush>();
        return services;
    }
}
