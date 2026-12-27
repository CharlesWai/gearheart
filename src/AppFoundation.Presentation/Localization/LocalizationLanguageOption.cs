using System;

namespace AppFoundation.Presentation.Localization;

public sealed class LocalizationLanguageOption
{
    public LocalizationLanguageOption(string code, string displayName)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("A language code is required.", nameof(code));
        }

        Code = code;
        DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
    }

    public string Code { get; }

    public string DisplayName { get; }
}
