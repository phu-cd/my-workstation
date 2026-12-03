namespace MyWorkstation.Agent.Core.Abstractions;

public sealed record SystemInfo(
    bool IsWindows,
    string OsDescription,
    int OsBuild,
    string Architecture,          // "x64" | "arm64" | "x86" | ...
    bool IsElevated,
    long FreeDiskBytes,
    bool WinGetAvailable,
    string? WinGetVersion,
    bool NetworkAvailable)
{
    public const int MinWindows10Build = 17763; // Windows 10 1809 — first build with a supported WinGet/App Installer
    public bool IsSupportedWindows => IsWindows && OsBuild >= MinWindows10Build;
}

public interface ISystemInspector
{
    Task<SystemInfo> InspectAsync(CancellationToken ct);
}
