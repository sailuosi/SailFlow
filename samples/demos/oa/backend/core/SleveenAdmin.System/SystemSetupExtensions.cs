using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SleveenAdmin.Foundation.Options;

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
        return services;
    }
}
