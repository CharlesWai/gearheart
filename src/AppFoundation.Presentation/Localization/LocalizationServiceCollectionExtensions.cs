using System;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace AppFoundation.Presentation.Localization;

public static class LocalizationServiceCollectionExtensions
{
    public const string SingleMachineValidationResourceBaseName =
        "AppFoundation.Presentation.Resources.SingleMachineValidationStrings";

    public static IServiceCollection AddAppLocalization(this IServiceCollection services)
    {
        if (services is null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        services.AddSingleton(
            new LocalizationResource(typeof(ILocalizationService).Assembly, SingleMachineValidationResourceBaseName));
        services.AddSingleton<ILocalizationService, LocalizationService>();

        return services;
    }

    public static IServiceCollection AddLocalizationResource(
        this IServiceCollection services,
        Assembly assembly,
        string baseName)
    {
        if (services is null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        services.AddSingleton(new LocalizationResource(assembly, baseName));
        return services;
    }
}
