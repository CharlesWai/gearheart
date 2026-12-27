using System;
using System.Threading;
using System.Threading.Tasks;
using AppFoundation.Business.SystemInfo;
using AppFoundation.Presentation.SingleMachineValidation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AppFoundation.Presentation.Tests;

[TestClass]
public sealed class SingleMachineValidationViewModelTests
{
    [TestMethod]
    public async Task RefreshPopulatesChecksAndClearsBusyStateAsyncTest()
    {
        var snapshot = CreateSnapshot();
        var viewModel = new SingleMachineValidationViewModel(new StubSystemInfoService(snapshot));

        await viewModel.RefreshCommand.ExecuteAsync(null);

        Assert.AreEqual(7, viewModel.Checks.Count);
        Assert.AreEqual(snapshot.FrameworkDescription, viewModel.Checks[0].Value);
        Assert.IsNull(viewModel.ErrorMessage);
        Assert.IsFalse(viewModel.HasError);
        Assert.IsFalse(viewModel.IsBusy);
    }

    [TestMethod]
    public async Task RefreshOnServiceFailureShowsErrorAndClearsBusyStateAsyncTest()
    {
        var viewModel = new SingleMachineValidationViewModel(
            new StubSystemInfoService(new InvalidOperationException("service failed")));

        await viewModel.RefreshCommand.ExecuteAsync(null);

        Assert.AreEqual(0, viewModel.Checks.Count);
        Assert.IsFalse(viewModel.IsBusy);
        Assert.IsTrue(viewModel.HasError);
        Assert.IsNotNull(viewModel.ErrorMessage);
        StringAssert.Contains(viewModel.ErrorMessage!, "service failed");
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
