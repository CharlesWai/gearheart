using System;
using System.Globalization;
using System.Resources;

namespace AppFoundation.Presentation.Resources;

internal static class SingleMachineValidationStrings
{
    private static readonly ResourceManager ResourceManager = new(
        "AppFoundation.Presentation.Resources.SingleMachineValidationStrings",
        typeof(SingleMachineValidationStrings).Assembly);

    internal static string RuntimeLabel => Get(nameof(RuntimeLabel));

    internal static string ClrVersionLabel => Get(nameof(ClrVersionLabel));

    internal static string OperatingSystemLabel => Get(nameof(OperatingSystemLabel));

    internal static string ProcessArchitectureLabel => Get(nameof(ProcessArchitectureLabel));

    internal static string OperatingSystemArchitectureLabel => Get(nameof(OperatingSystemArchitectureLabel));

    internal static string MachineNameLabel => Get(nameof(MachineNameLabel));

    internal static string BaseDirectoryLabel => Get(nameof(BaseDirectoryLabel));

    internal static string RefreshFailedFormat => Get(nameof(RefreshFailedFormat));

    private static string Get(string name)
    {
        return ResourceManager.GetString(name, CultureInfo.CurrentUICulture)
            ?? throw new InvalidOperationException($"Missing resource: {name}.");
    }
}
