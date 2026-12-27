namespace AppFoundation.Business.SystemInfo;

public interface ISystemInfoProvider
{
    SystemInfoSnapshot GetSnapshot();
}
