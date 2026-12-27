using System;
using System.Reflection;

namespace AppFoundation.Presentation.Localization;

public sealed class LocalizationResource
{
    public LocalizationResource(Assembly assembly, string baseName)
    {
        Assembly = assembly ?? throw new ArgumentNullException(nameof(assembly));
        if (string.IsNullOrWhiteSpace(baseName))
        {
            throw new ArgumentException("A resource base name is required.", nameof(baseName));
        }

        BaseName = baseName;
    }

    public Assembly Assembly { get; }

    public string BaseName { get; }
}
