using System;
using System.Runtime.InteropServices;
using AppFoundation.Business.SystemInfo;

namespace AppFoundation.Drivers.SystemInfo;

public sealed class SystemInfoProvider : ISystemInfoProvider
{
    public SystemInfoSnapshot GetSnapshot()
    {
        return new SystemInfoSnapshot(
            RuntimeInformation.FrameworkDescription,
            Environment.Version.ToString(),
            RuntimeInformation.OSDescription,
            RuntimeInformation.ProcessArchitecture.ToString(),
            RuntimeInformation.OSArchitecture.ToString(),
            Environment.Is64BitProcess,
            Environment.MachineName,
            AppDomain.CurrentDomain.BaseDirectory);
    }
}
