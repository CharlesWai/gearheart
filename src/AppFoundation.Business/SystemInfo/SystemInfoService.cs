using System;
using System.Threading;
using System.Threading.Tasks;

namespace AppFoundation.Business.SystemInfo;

public sealed class SystemInfoService : ISystemInfoService
{
    private readonly ISystemInfoProvider _systemInfoProvider;

    public SystemInfoService(ISystemInfoProvider systemInfoProvider)
    {
        _systemInfoProvider = systemInfoProvider ?? throw new ArgumentNullException(nameof(systemInfoProvider));
    }

    public Task<SystemInfoSnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_systemInfoProvider.GetSnapshot());
    }
}
