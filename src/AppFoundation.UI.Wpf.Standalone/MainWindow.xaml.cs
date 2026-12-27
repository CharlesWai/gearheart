using System;
using System.Windows;
using AppFoundation.Presentation.SingleMachineValidation;

namespace AppFoundation.UI.Wpf.Standalone;

public partial class MainWindow : Window
{
    private readonly SingleMachineValidationViewModel _viewModel;

    public MainWindow(SingleMachineValidationViewModel viewModel)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        DataContext = _viewModel;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await _viewModel.RefreshCommand.ExecuteAsync(null);
    }
}
