using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AppFoundation.Business.SystemInfo;
using AppFoundation.Presentation.Resources;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppFoundation.Presentation.SingleMachineValidation;

public partial class SingleMachineValidationViewModel : ObservableObject
{
    private readonly ISystemInfoService _systemInfoService;

    public SingleMachineValidationViewModel(ISystemInfoService systemInfoService)
    {
        _systemInfoService = systemInfoService ?? throw new ArgumentNullException(nameof(systemInfoService));
    }

    public ObservableCollection<SingleMachineValidationCheck> Checks { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    [ObservableProperty]
    private bool _isBusy;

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
            var checks = new[]
            {
                new SingleMachineValidationCheck(SingleMachineValidationStrings.RuntimeLabel, snapshot.FrameworkDescription),
                new SingleMachineValidationCheck(SingleMachineValidationStrings.ClrVersionLabel, snapshot.ClrVersion),
                new SingleMachineValidationCheck(SingleMachineValidationStrings.OperatingSystemLabel, snapshot.OperatingSystemDescription),
                new SingleMachineValidationCheck(SingleMachineValidationStrings.ProcessArchitectureLabel, snapshot.ProcessArchitecture),
                new SingleMachineValidationCheck(SingleMachineValidationStrings.OperatingSystemArchitectureLabel, snapshot.OperatingSystemArchitecture),
                new SingleMachineValidationCheck(SingleMachineValidationStrings.MachineNameLabel, snapshot.MachineName),
                new SingleMachineValidationCheck(SingleMachineValidationStrings.BaseDirectoryLabel, snapshot.BaseDirectory),
            };

            Checks.Clear();
            foreach (var check in checks)
            {
                Checks.Add(check);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ErrorMessage = string.Format(
                CultureInfo.CurrentCulture,
                SingleMachineValidationStrings.RefreshFailedFormat,
                exception.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
