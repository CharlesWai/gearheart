using System;
using System.ComponentModel;
using System.Globalization;

namespace AppFoundation.Presentation.Localization;

public interface ILocalizationService : INotifyPropertyChanged
{
    CultureInfo CurrentUICulture { get; }

    string this[string key] { get; }

    event EventHandler? CultureChanged;

    void SetCulture(CultureInfo culture);
}
