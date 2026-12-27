using System;
using Microsoft.Extensions.DependencyInjection;

namespace AppFoundation.Business.SystemInfo;

public static class SystemInfoServiceCollectionExtensions
{
    public static IServiceCollection AddSystemInfo(this IServiceCollection services)
    {
        if (services is null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        services.AddSingleton<ISystemInfoService, SystemInfoService>();
        return services;
    }
}
