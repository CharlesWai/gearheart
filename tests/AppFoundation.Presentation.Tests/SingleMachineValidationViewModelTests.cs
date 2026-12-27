using System;
using System.Globalization;
using System.Resources;
using System.Threading;
using System.Threading.Tasks;
using AppFoundation.Business.SystemInfo;
using AppFoundation.Presentation.Localization;
using AppFoundation.Presentation.SingleMachineValidation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AppFoundation.Presentation.Tests;

[TestClass]
public sealed class SingleMachineValidationViewModelTests
{
    private const string SharedResourceBaseName =
        "AppFoundation.Presentation.Resources.SingleMachineValidationStrings";

    [TestMethod]
    public async Task RefreshPopulatesChecksAndClearsBusyStateAsyncTest()
    {
        using var cultureScope = new CultureScope();
        var localization = CreateLocalization();
        localization.SetCulture(CultureInfo.GetCultureInfo("en-US"));
        var snapshot = CreateSnapshot();
        using var viewModel = new SingleMachineValidationViewModel(
            new StubSystemInfoService(snapshot),
            localization);

        await viewModel.RefreshCommand.ExecuteAsync(null);

        Assert.AreEqual(7, viewModel.Checks.Count);
        Assert.AreEqual(snapshot.FrameworkDescription, viewModel.Checks[0].Value);
        Assert.AreEqual(localization["RuntimeLabel"], viewModel.Checks[0].Label);
        Assert.IsNull(viewModel.ErrorMessage);
        Assert.IsFalse(viewModel.HasError);
        Assert.IsFalse(viewModel.IsBusy);
    }

    [TestMethod]
    public async Task RefreshOnServiceFailureShowsLocalizedErrorWithoutRawExceptionTextAsyncTest()
    {
        using var cultureScope = new CultureScope();
        var localization = CreateLocalization();
        localization.SetCulture(CultureInfo.GetCultureInfo("en-US"));
        using var viewModel = new SingleMachineValidationViewModel(
            new StubSystemInfoService(new InvalidOperationException("service failed")),
            localization);

        await viewModel.RefreshCommand.ExecuteAsync(null);

        Assert.AreEqual(0, viewModel.Checks.Count);
        Assert.IsFalse(viewModel.IsBusy);
        Assert.IsTrue(viewModel.HasError);
        Assert.IsNotNull(viewModel.ErrorMessage);
        Assert.AreEqual(localization["RefreshFailed"], viewModel.ErrorMessage);
        Assert.IsFalse(viewModel.ErrorMessage!.Contains("service failed", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ChangingLanguageUpdatesChecksWithoutRestartAsyncTest()
    {
        using var cultureScope = new CultureScope();
        var localization = CreateLocalization();
        localization.SetCulture(CultureInfo.GetCultureInfo("en-US"));
        using var viewModel = new SingleMachineValidationViewModel(
            new StubSystemInfoService(CreateSnapshot()),
            localization);
        await viewModel.RefreshCommand.ExecuteAsync(null);

        viewModel.SelectedLanguageCode = "zh-CN";

        Assert.AreEqual("zh-CN", localization.CurrentUICulture.Name);
        Assert.AreEqual("运行时", viewModel.Checks[0].Label);

        viewModel.SelectedLanguageCode = "en-US";

        Assert.AreEqual("Runtime", viewModel.Checks[0].Label);
    }

    [TestMethod]
    public void LocalizationServiceRaisesChangeNotificationsWhenCultureChangesTest()
    {
        using var cultureScope = new CultureScope();
        var localization = CreateLocalization();
        var cultureChangeWasRaised = false;
        var propertyChangeWasRaised = false;
        localization.CultureChanged += (_, _) => cultureChangeWasRaised = true;
        localization.PropertyChanged += (_, args) =>
        {
            propertyChangeWasRaised |= string.IsNullOrEmpty(args.PropertyName);
        };

        localization.SetCulture(CultureInfo.GetCultureInfo("zh-CN"));

        Assert.IsTrue(cultureChangeWasRaised);
        Assert.IsTrue(propertyChangeWasRaised);
        Assert.AreEqual("运行时", localization["RuntimeLabel"]);
    }

    [TestMethod]
    public void SharedResourceSetsContainRequiredKeysInEnglishAndChineseTest()
    {
        var resourceManager = new ResourceManager(
            SharedResourceBaseName,
            typeof(ILocalizationService).Assembly);
        var keys = new[]
        {
            "RuntimeLabel",
            "ClrVersionLabel",
            "OperatingSystemLabel",
            "ProcessArchitectureLabel",
            "OperatingSystemArchitectureLabel",
            "MachineNameLabel",
            "BaseDirectoryLabel",
            "RefreshFailed",
            "LanguageEnglishName",
            "LanguageChineseSimplifiedName",
        };

        foreach (var key in keys)
        {
            Assert.IsNotNull(resourceManager.GetString(key, CultureInfo.GetCultureInfo("en-US")), key);
            Assert.IsNotNull(resourceManager.GetString(key, CultureInfo.GetCultureInfo("zh-CN")), key);
        }
    }

    private static LocalizationService CreateLocalization()
    {
        return new LocalizationService(new[]
        {
            new LocalizationResource(typeof(ILocalizationService).Assembly, SharedResourceBaseName),
        });
    }

    private static SystemInfoSnapshot CreateSnapshot()
    {
        return new SystemInfoSnapshot(
            ".NET Framework 4.8",
            "4.0.30319",
            "Windows test",
            "X64",
            "X64",
            true,
            "test-machine",
            "C:\\test");
    }

    private sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo _originalUICulture = CultureInfo.CurrentUICulture;
        private readonly CultureInfo _originalCulture = CultureInfo.CurrentCulture;

        public void Dispose()
        {
            CultureInfo.CurrentUICulture = _originalUICulture;
            CultureInfo.CurrentCulture = _originalCulture;
        }
    }

    private sealed class StubSystemInfoService : ISystemInfoService
    {
        private readonly SystemInfoSnapshot? _snapshot;
        private readonly Exception? _exception;

        public StubSystemInfoService(SystemInfoSnapshot snapshot)
        {
            _snapshot = snapshot;
        }

        public StubSystemInfoService(Exception exception)
        {
            _exception = exception;
        }

        public Task<SystemInfoSnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_exception is not null)
            {
                return Task.FromException<SystemInfoSnapshot>(_exception);
            }

            return Task.FromResult(_snapshot!);
        }
    }
}
