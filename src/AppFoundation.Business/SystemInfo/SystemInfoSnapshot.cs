using System;

namespace AppFoundation.Business.SystemInfo;

public sealed class SystemInfoSnapshot
{
    public SystemInfoSnapshot(
        string frameworkDescription,
        string clrVersion,
        string operatingSystemDescription,
        string processArchitecture,
        string operatingSystemArchitecture,
        bool is64BitProcess,
        string machineName,
        string baseDirectory)
    {
        FrameworkDescription = frameworkDescription ?? throw new ArgumentNullException(nameof(frameworkDescription));
        ClrVersion = clrVersion ?? throw new ArgumentNullException(nameof(clrVersion));
        OperatingSystemDescription = operatingSystemDescription ?? throw new ArgumentNullException(nameof(operatingSystemDescription));
        ProcessArchitecture = processArchitecture ?? throw new ArgumentNullException(nameof(processArchitecture));
        OperatingSystemArchitecture = operatingSystemArchitecture ?? throw new ArgumentNullException(nameof(operatingSystemArchitecture));
        Is64BitProcess = is64BitProcess;
        MachineName = machineName ?? throw new ArgumentNullException(nameof(machineName));
        BaseDirectory = baseDirectory ?? throw new ArgumentNullException(nameof(baseDirectory));
    }

    public string FrameworkDescription { get; }

    public string ClrVersion { get; }

    public string OperatingSystemDescription { get; }

    public string ProcessArchitecture { get; }

    public string OperatingSystemArchitecture { get; }

    public bool Is64BitProcess { get; }

    public string MachineName { get; }

    public string BaseDirectory { get; }
}
