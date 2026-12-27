using System.Threading;
using System.Threading.Tasks;

namespace AppFoundation.Business.SystemInfo;

public interface ISystemInfoService
{
    Task<SystemInfoSnapshot> GetSnapshotAsync(CancellationToken cancellationToken);
}
