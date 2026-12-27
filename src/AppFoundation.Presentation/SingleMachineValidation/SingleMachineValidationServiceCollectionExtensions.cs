using System;
using Microsoft.Extensions.DependencyInjection;

namespace AppFoundation.Presentation.SingleMachineValidation;

public static class SingleMachineValidationServiceCollectionExtensions
{
    public static IServiceCollection AddSingleMachineValidation(this IServiceCollection services)
    {
        if (services is null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        services.AddScoped<SingleMachineValidationViewModel>();
        return services;
    }
}
