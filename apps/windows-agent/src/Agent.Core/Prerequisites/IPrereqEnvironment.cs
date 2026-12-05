namespace MyWorkstation.Agent.Core.Prerequisites;

public sealed record DownloadProgress(long Bytes, long? Total);

/// <summary>All side effects of the prerequisite phase. The real implementation is Windows-only (Agent.Infrastructure); tests use a fake.</summary>
public interface IPrereqEnvironment
{
    Task<PrereqFacts> GatherFactsAsync(CancellationToken ct);
    /// <summary>GET the GitHub "latest release" JSON of microsoft/winget-cli.</summary>
    Task<string> FetchLatestReleaseJsonAsync(CancellationToken ct);
    Task DownloadAsync(Uri url, string destinationPath, long maxBytes, IProgress<DownloadProgress>? progress, CancellationToken ct);
    /// <summary>Authenticode check (Get-AuthenticodeSignature) of an .msix/.appx/.msixbundle.</summary>
    Task<SignatureInfo> GetSignatureAsync(string path, CancellationToken ct);
    /// <summary>Re-register an already present App Installer package for this user (fixes missing winget alias).</summary>
    Task<AppxResult> RegisterExistingAsync(CancellationToken ct);
    /// <summary>Add-AppxPackage bundle with dependency packages, for the current user.</summary>
    Task<AppxResult> InstallPackagesAsync(string bundlePath, IReadOnlyList<string> dependencyPaths, CancellationToken ct);
    /// <summary>Fallback: Microsoft.WinGet.Client module → Repair-WinGetPackageManager.</summary>
    Task<AppxResult> RepairWithModuleAsync(CancellationToken ct);
    /// <summary>Reload PATH (machine+user) and add %LOCALAPPDATA%\Microsoft\WindowsApps in this process.</summary>
    void RefreshProcessPath();
    Task<WinGetProbe> ProbeWinGetAsync(CancellationToken ct);
    string CreateTempDirectory();
    void DeleteDirectory(string path);
    Task DelayAsync(TimeSpan delay, CancellationToken ct);
}
