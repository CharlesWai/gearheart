using System;
using AppFoundation.Business.SystemInfo;
using Microsoft.Extensions.DependencyInjection;

namespace AppFoundation.Drivers.SystemInfo;

public static class SystemInfoDriverServiceCollectionExtensions
{
    public static IServiceCollection AddSystemInfoDriver(this IServiceCollection services)
    {
        if (services is null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        services.AddSingleton<ISystemInfoProvider, SystemInfoProvider>();
        return services;
    }
}
