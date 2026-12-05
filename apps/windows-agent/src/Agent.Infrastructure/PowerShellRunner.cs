using System.Text;
using MyWorkstation.Agent.Core.Prerequisites;

namespace MyWorkstation.Agent.Infrastructure;

/// <summary>
/// Runs ONE of the fixed scripts in <see cref="PrereqScripts"/> in Windows PowerShell 5.1 (the only host with the Appx module on every Win10).
/// Scripts are constants; variable input (file paths) travels only through MW_* environment variables, never concatenated into code.
/// </summary>
public sealed class PowerShellRunner(ProcessRunner runner)
{
    public static string ExePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "WindowsPowerShell", "v1.0", "powershell.exe");

    public async Task<(int ExitCode, string Output, bool TimedOut, bool Cancelled)> RunAsync(string script, IReadOnlyDictionary<string, string>? env, TimeSpan timeout, CancellationToken ct)
    {
        var full = "[Console]::OutputEncoding=[Text.Encoding]::UTF8; $ErrorActionPreference='Stop'; $ProgressPreference='SilentlyContinue'; " + script;
        var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(full));
        var r = await runner.RunWithEnvAsync(ExePath, ["-NoLogo", "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-EncodedCommand", encoded], timeout, ct, env);
        return (r.ExitCode, r.StdOut + (string.IsNullOrWhiteSpace(r.StdErr) ? "" : "\n" + r.StdErr), r.TimedOut, r.Cancelled);
    }
}

public static class PrereqScripts
{
    public const string Signature =
        "$s = Get-AuthenticodeSignature -LiteralPath $env:MW_FILE; " +
        "$subj = ''; if ($s.SignerCertificate) { $subj = $s.SignerCertificate.Subject }; " +
        "Write-Output ('MWSIG|' + $s.Status + '|' + $subj)";

    public const string AppInstallerVersion =
        "$p = Get-AppxPackage -Name Microsoft.DesktopAppInstaller | Sort-Object Version -Descending | Select-Object -First 1; " +
        "if ($p) { Write-Output ('MWPKG|' + $p.Version + '|' + $p.InstallLocation) } else { Write-Output 'MWPKG||' }";

    public const string RegisterExisting =
        "try { $p = Get-AppxPackage -Name Microsoft.DesktopAppInstaller | Sort-Object Version -Descending | Select-Object -First 1; " +
        "if (-not $p) { throw 'Chưa có gói Microsoft.DesktopAppInstaller.' }; " +
        "Add-AppxPackage -DisableDevelopmentMode -Register (Join-Path $p.InstallLocation 'AppxManifest.xml'); Write-Output 'MWOK' } " +
        "catch { $m = ($_.Exception.Message -replace '\\s+',' '); if ($m.Length -gt 600) { $m = $m.Substring(0,600) }; Write-Output ('MWERR|' + $_.Exception.HResult + '|' + $m) }";

    public const string InstallPackages =
        "try { $deps = @(); if ($env:MW_DEPS) { $deps = @($env:MW_DEPS -split '\\|') }; " +
        "if ($deps.Count -gt 0) { Add-AppxPackage -Path $env:MW_BUNDLE -DependencyPath $deps } else { Add-AppxPackage -Path $env:MW_BUNDLE }; Write-Output 'MWOK' } " +
        "catch { $m = ($_.Exception.Message -replace '\\s+',' '); if ($m.Length -gt 600) { $m = $m.Substring(0,600) }; Write-Output ('MWERR|' + $_.Exception.HResult + '|' + $m) }";

    // Official Microsoft module from the PowerShell Gallery; the repair downloads Microsoft-signed packages itself.
    public const string RepairWithModule =
        "try { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; " +
        "if (-not (Get-Module -ListAvailable -Name Microsoft.WinGet.Client)) { " +
        "Install-PackageProvider -Name NuGet -MinimumVersion 2.8.5.201 -Force -Scope CurrentUser | Out-Null; " +
        "Install-Module -Name Microsoft.WinGet.Client -Repository PSGallery -Scope CurrentUser -Force -AllowClobber }; " +
        "Import-Module Microsoft.WinGet.Client; Repair-WinGetPackageManager -Latest -Force; Write-Output 'MWOK' } " +
        "catch { $m = ($_.Exception.Message -replace '\\s+',' '); if ($m.Length -gt 600) { $m = $m.Substring(0,600) }; Write-Output ('MWERR|' + $_.Exception.HResult + '|' + $m) }";
}
