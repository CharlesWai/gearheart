using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AppFoundation.Business.SystemInfo;
using AppFoundation.Presentation.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppFoundation.Presentation.SingleMachineValidation;

public partial class SingleMachineValidationViewModel : ObservableObject, IDisposable
{
    private readonly ISystemInfoService _systemInfoService;
    private readonly ILocalizationService _localizationService;
    private SystemInfoSnapshot? _lastSnapshot;
    private bool _isDisposed;

    public SingleMachineValidationViewModel(
        ISystemInfoService systemInfoService,
        ILocalizationService localizationService)
    {
        _systemInfoService = systemInfoService ?? throw new ArgumentNullException(nameof(systemInfoService));
        _localizationService = localizationService ?? throw new ArgumentNullException(nameof(localizationService));

        Languages = new[]
        {
            new LocalizationLanguageOption("en-US", _localizationService["LanguageEnglishName"]),
            new LocalizationLanguageOption("zh-CN", _localizationService["LanguageChineseSimplifiedName"]),
        };
        _selectedLanguageCode = ResolveLanguageCode(_localizationService.CurrentUICulture.Name);
        _localizationService.CultureChanged += OnCultureChanged;
    }

    public ObservableCollection<SingleMachineValidationCheck> Checks { get; } = new();

    public ILocalizationService Localization => _localizationService;

    public IReadOnlyList<LocalizationLanguageOption> Languages { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _selectedLanguageCode = "en-US";

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    [RelayCommand]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;

        try
        {
            var snapshot = await _systemInfoService.GetSnapshotAsync(cancellationToken);
            _lastSnapshot = snapshot;
            PopulateChecks(snapshot);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            ErrorMessage = _localizationService["RefreshFailed"];
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _localizationService.CultureChanged -= OnCultureChanged;
    }

    partial void OnSelectedLanguageCodeChanged(string value)
    {
        if (_isDisposed || string.IsNullOrWhiteSpace(value) || !IsSupportedLanguage(value))
        {
            return;
        }

        _localizationService.SetCulture(CultureInfo.GetCultureInfo(value));
    }

    private void OnCultureChanged(object? sender, EventArgs e)
    {
        if (_lastSnapshot is not null)
        {
            PopulateChecks(_lastSnapshot);
        }

        if (HasError)
        {
            ErrorMessage = _localizationService["RefreshFailed"];
        }
    }

    private void PopulateChecks(SystemInfoSnapshot snapshot)
    {
        var checks = new[]
        {
            new SingleMachineValidationCheck(_localizationService["RuntimeLabel"], snapshot.FrameworkDescription),
            new SingleMachineValidationCheck(_localizationService["ClrVersionLabel"], snapshot.ClrVersion),
            new SingleMachineValidationCheck(_localizationService["OperatingSystemLabel"], snapshot.OperatingSystemDescription),
            new SingleMachineValidationCheck(_localizationService["ProcessArchitectureLabel"], snapshot.ProcessArchitecture),
            new SingleMachineValidationCheck(_localizationService["OperatingSystemArchitectureLabel"], snapshot.OperatingSystemArchitecture),
            new SingleMachineValidationCheck(_localizationService["MachineNameLabel"], snapshot.MachineName),
            new SingleMachineValidationCheck(_localizationService["BaseDirectoryLabel"], snapshot.BaseDirectory),
        };

        Checks.Clear();
        foreach (var check in checks)
        {
            Checks.Add(check);
        }
    }

    private bool IsSupportedLanguage(string code)
    {
        foreach (var language in Languages)
        {
            if (string.Equals(language.Code, code, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string ResolveLanguageCode(string cultureName)
    {
        return cultureName.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? "zh-CN" : "en-US";
    }
}
