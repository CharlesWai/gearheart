using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Resources;

namespace AppFoundation.Presentation.Localization;

public sealed class LocalizationService : ILocalizationService
{
    private readonly object _cultureLock = new();
    private readonly IReadOnlyList<ResourceManager> _resourceManagers;
    private CultureInfo _currentUICulture;

    public LocalizationService(IEnumerable<LocalizationResource> resources)
    {
        if (resources is null)
        {
            throw new ArgumentNullException(nameof(resources));
        }

        _resourceManagers = resources
            .Select(resource => new ResourceManager(resource.BaseName, resource.Assembly))
            .ToArray();

        if (_resourceManagers.Count == 0)
        {
            throw new ArgumentException("At least one localization resource is required.", nameof(resources));
        }

        _currentUICulture = CultureInfo.CurrentUICulture;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler? CultureChanged;

    public CultureInfo CurrentUICulture
    {
        get
        {
            lock (_cultureLock)
            {
                return _currentUICulture;
            }
        }
    }

    public string this[string key]
    {
        get
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("A resource key is required.", nameof(key));
            }

            var culture = CurrentUICulture;
            foreach (var resourceManager in _resourceManagers)
            {
                var value = resourceManager.GetString(key, culture);
                if (value is not null)
                {
                    return value;
                }
            }

            throw new InvalidOperationException($"Missing localization resource key '{key}'.");
        }
    }

    public void SetCulture(CultureInfo culture)
    {
        if (culture is null)
        {
            throw new ArgumentNullException(nameof(culture));
        }

        lock (_cultureLock)
        {
            _currentUICulture = culture;
        }

        CultureInfo.CurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        CultureChanged?.Invoke(this, EventArgs.Empty);
    }
}
