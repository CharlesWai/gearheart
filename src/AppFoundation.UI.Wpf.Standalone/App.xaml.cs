using System;
using System.Globalization;
using System.Windows;
using AppFoundation.Business.SystemInfo;
using AppFoundation.Drivers.SystemInfo;
using AppFoundation.Hosting;
using AppFoundation.Presentation.SingleMachineValidation;
using AppFoundation.UI.Wpf.Standalone.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AppFoundation.UI.Wpf.Standalone;

public partial class App : Application
{
    private IHost? _host;
    private IServiceScope? _windowScope;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            _host = AppFoundationHost.CreateDefaultBuilder(e.Args)
                .ConfigureServices(services =>
                {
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
            MessageBox.Show(
                string.Format(CultureInfo.CurrentCulture, Strings.StartupErrorFormat, exception.Message),
                Strings.StartupErrorTitle,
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
                MessageBox.Show(
                    string.Format(CultureInfo.CurrentCulture, Strings.ShutdownErrorFormat, exception.Message),
                    Strings.ShutdownErrorTitle,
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
}
