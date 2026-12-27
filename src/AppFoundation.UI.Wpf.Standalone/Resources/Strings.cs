using System;
using System.Globalization;
using System.Resources;

namespace AppFoundation.UI.Wpf.Standalone.Resources;

public static class Strings
{
    private static readonly ResourceManager ResourceManager = new(
        "AppFoundation.UI.Wpf.Standalone.Resources.Strings",
        typeof(Strings).Assembly);

    public static string WindowTitle => Get(nameof(WindowTitle));

    public static string EyebrowText => Get(nameof(EyebrowText));

    public static string HeadingText => Get(nameof(HeadingText));

    public static string SubtitleText => Get(nameof(SubtitleText));

    public static string EnvironmentSection => Get(nameof(EnvironmentSection));

    public static string RefreshButtonText => Get(nameof(RefreshButtonText));

    public static string BusyText => Get(nameof(BusyText));

    public static string HostNoticeText => Get(nameof(HostNoticeText));

    public static string StartupErrorTitle => Get(nameof(StartupErrorTitle));

    public static string StartupErrorFormat => Get(nameof(StartupErrorFormat));

    public static string ShutdownErrorTitle => Get(nameof(ShutdownErrorTitle));

    public static string ShutdownErrorFormat => Get(nameof(ShutdownErrorFormat));

    private static string Get(string name)
    {
        return ResourceManager.GetString(name, CultureInfo.CurrentUICulture)
            ?? throw new InvalidOperationException($"Missing resource: {name}.");
    }
}
