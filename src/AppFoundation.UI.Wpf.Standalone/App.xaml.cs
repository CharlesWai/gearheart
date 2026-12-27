using System;
using System.Diagnostics;
using System.Globalization;
using System.Resources;
using System.Windows;
using AppFoundation.Business.SystemInfo;
using AppFoundation.Drivers.SystemInfo;
using AppFoundation.Hosting;
using AppFoundation.Presentation.Localization;
using AppFoundation.Presentation.SingleMachineValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AppFoundation.UI.Wpf.Standalone;

public partial class App : Application
{
    private const string UiResourceBaseName = "AppFoundation.UI.Wpf.Standalone.Resources.Strings";

    private IHost? _host;
    private IServiceScope? _windowScope;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var startupCulture = GetStartupCulture();
        CultureInfo.CurrentUICulture = startupCulture;
        CultureInfo.CurrentCulture = startupCulture;

        try
        {
            _host = AppFoundationHost.CreateDefaultBuilder(e.Args)
                .ConfigureServices(services =>
                {
                    services.AddAppLocalization();
                    services.AddLocalizationResource(typeof(App).Assembly, UiResourceBaseName);
                    services.AddSystemInfoDriver();
                    services.AddSystemInfo();
                    services.AddSingleMachineValidation();
                    services.AddScoped<MainWindow>();
                })
                .Build();

            await _host.StartAsync();

            _windowScope = _host.Services.CreateScope();
            var window = _windowScope.ServiceProvider.GetRequiredService<MainWindow>();
            MainWindow = window;
            window.Show();
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            MessageBox.Show(
                GetUiText("StartupErrorText"),
                GetUiText("StartupErrorTitle"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _windowScope?.Dispose();
        _windowScope = null;

        if (_host is not null)
        {
            try
            {
                _host.StopAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                Debug.WriteLine(exception);
                MessageBox.Show(
                    GetUiText("ShutdownErrorText"),
                    GetUiText("ShutdownErrorTitle"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                _host.Dispose();
                _host = null;
            }
        }

        base.OnExit(e);
    }

    private static CultureInfo GetStartupCulture()
    {
        var cultureName = CultureInfo.CurrentUICulture.Name;
        return cultureName.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
            ? CultureInfo.GetCultureInfo("zh-CN")
            : CultureInfo.GetCultureInfo("en-US");
    }

    private static string GetUiText(string key)
    {
        // Why: fatal startup/shutdown paths may run before IHost/DI can supply ILocalizationService.
        var resourceManager = new ResourceManager(UiResourceBaseName, typeof(App).Assembly);
        return resourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
    }
}
