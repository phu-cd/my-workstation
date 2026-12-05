using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Principal;
using MyWorkstation.Agent.Core.Abstractions;

namespace MyWorkstation.Agent.Infrastructure;

/// <summary>Reads OS, architecture, elevation, free disk, WinGet and network status. Read-only; changes nothing.</summary>
public sealed class SystemInspector(IProcessRunner runner, Func<string> wingetExeProvider) : ISystemInspector
{
    public SystemInspector(IProcessRunner runner, string wingetExe = "winget") : this(runner, () => wingetExe) { }
    private string wingetExe => wingetExeProvider();
    public async Task<SystemInfo> InspectAsync(CancellationToken ct)
    {
        var isWin = OperatingSystem.IsWindows();
        var build = isWin ? Environment.OSVersion.Version.Build : 0;
        var arch = RuntimeInformation.OSArchitecture switch
        {
            Architecture.X64 => "x64",
            Architecture.Arm64 => "arm64",
            Architecture.X86 => "x86",
            var a => a.ToString().ToLowerInvariant(),
        };
        var elevated = false;
        if (OperatingSystem.IsWindows())
        {
            using var id = WindowsIdentity.GetCurrent();
            elevated = new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }
        long free = 0;
        try
        {
            var root = Path.GetPathRoot(isWin ? Environment.GetFolderPath(Environment.SpecialFolder.Windows) : "/") ?? "/";
            free = new DriveInfo(root).AvailableFreeSpace;
        }
        catch { /* unknown → 0 → planner reports low disk */ }

        string? wingetVersion = null;
        if (isWin)
        {
            var r = await runner.RunAsync(wingetExe, ["--version"], TimeSpan.FromSeconds(30), ct);
            if (r.ExitCode == 0) wingetVersion = r.StdOut.Trim();
        }
        return new SystemInfo(isWin, RuntimeInformation.OSDescription, build, arch, elevated, free, wingetVersion is not null, wingetVersion, await NetworkAsync(ct));
    }

    private static async Task<bool> NetworkAsync(CancellationToken ct)
    {
        if (!NetworkInterface.GetIsNetworkAvailable()) return false;
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(5));
            var addrs = await Dns.GetHostAddressesAsync("cdn.winget.microsoft.com", cts.Token);
            return addrs.Length > 0;
        }
        catch { return false; }
    }
}
