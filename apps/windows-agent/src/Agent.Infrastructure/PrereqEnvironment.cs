using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;
using MyWorkstation.Agent.Core.Abstractions;
using MyWorkstation.Agent.Core.Logging;
using MyWorkstation.Agent.Core.Prerequisites;

namespace MyWorkstation.Agent.Infrastructure;

/// <summary>Real (Windows) implementation of the prerequisite side effects. Not unit-tested on Linux — see docs/WARNINGS.md.</summary>
public sealed class PrereqEnvironment : IPrereqEnvironment
{
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(30);
    private readonly ProcessRunner _runner = new();
    private readonly PowerShellRunner _ps;
    private readonly IRunLogger _log;
    private readonly HttpClient _http;

    public PrereqEnvironment(IRunLogger log)
    {
        _log = log;
        _ps = new PowerShellRunner(_runner);
        var handler = new SocketsHttpHandler { AllowAutoRedirect = true, MaxAutomaticRedirections = 8, ConnectTimeout = TimeSpan.FromSeconds(20) };
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(30) };
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("MyWorkstation-Agent", "0.2"));
    }

    public async Task<PrereqFacts> GatherFactsAsync(CancellationToken ct)
    {
        var isWin = OperatingSystem.IsWindows();
        var arch = RuntimeInformation.OSArchitecture switch { Architecture.X64 => "x64", Architecture.Arm64 => "arm64", Architecture.X86 => "x86", var a => a.ToString().ToLowerInvariant() };
        var elevated = false; string? edition = null; var appx = false;
        if (isWin)
        {
            using var id = WindowsIdentity.GetCurrent();
            elevated = new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            try { using var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"); edition = k?.GetValue("EditionID") as string; } catch { }
            try { using var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\AppXSvc"); appx = k is not null; } catch { }
        }
        long free = 0;
        try { free = new DriveInfo(Path.GetPathRoot(Path.GetTempPath())!).AvailableFreeSpace; } catch { }

        var probe = isWin ? await ProbeWinGetAsync(ct) : WinGetProbe.NotFound("không phải Windows");
        string? pkgVersion = null;
        if (isWin && !probe.Working)
        {
            var (_, o, _, _) = await _ps.RunAsync(PrereqScripts.AppInstallerVersion, null, TimeSpan.FromSeconds(60), ct);
            var line = o.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("MWPKG|", StringComparison.Ordinal));
            var parts = line?.Split('|');
            if (parts is { Length: >= 2 } && parts[1].Length > 0) pkgVersion = parts[1];
        }
        var online = isWin && await CanReachGitHubAsync(ct);
        return new PrereqFacts(isWin, isWin ? Environment.OSVersion.Version.Build : 0, arch, elevated, edition, appx, online, free, probe, pkgVersion);
    }

    private async Task<bool> CanReachGitHubAsync(CancellationToken ct)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(10));
            using var req = new HttpRequestMessage(HttpMethod.Head, "https://github.com/microsoft/winget-cli");
            using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token);
            return true; // any HTTP answer = reachable
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) { _log.Warn($"Không kết nối được github.com: {ex.GetType().Name}: {ex.Message}"); return false; }
    }

    public async Task<string> FetchLatestReleaseJsonAsync(CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, WinGetRelease.LatestApiUrl);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            using var resp = await _http.SendAsync(req, ct);
            if (resp.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests) throw new PrereqException("release.rate_limited", "GitHub API giới hạn truy cập.", true);
            if (!resp.IsSuccessStatusCode) throw new PrereqException("release.http", $"GitHub API trả về {(int)resp.StatusCode}.", true);
            return await resp.Content.ReadAsStringAsync(ct);
        }
        catch (HttpRequestException ex) { throw new PrereqException("release.http", $"Không gọi được GitHub API: {ex.Message}", true); }
    }

    private static bool IsGitHubHost(Uri u) =>
        u.Scheme == Uri.UriSchemeHttps && (u.Host == "github.com" || u.Host.EndsWith(".githubusercontent.com", StringComparison.Ordinal));

    public async Task DownloadAsync(Uri url, string destinationPath, long maxBytes, IProgress<DownloadProgress>? progress, CancellationToken ct)
    {
        if (!WinGetRelease.IsOfficialUrl(url)) throw new PrereqException("download.untrusted_url", $"Từ chối tải từ địa chỉ không chính thức: {url}");
        try
        {
            using var resp = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            var final = resp.RequestMessage?.RequestUri ?? url;
            if (!IsGitHubHost(final)) throw new PrereqException("download.untrusted_redirect", $"GitHub chuyển hướng tới địa chỉ lạ ({final.Host}) — dừng vì an toàn.");
            if (!resp.IsSuccessStatusCode) throw new PrereqException("download.http", $"Máy chủ trả về {(int)resp.StatusCode}.", true);
            var total = resp.Content.Headers.ContentLength;
            if (total > maxBytes) throw new PrereqException("download.too_large", $"Tệp lớn bất thường ({total / 1024 / 1024} MB).");
            await using var src = await resp.Content.ReadAsStreamAsync(ct);
            await using var dst = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            var buf = new byte[81920]; long read = 0; var last = Environment.TickCount64; int n;
            while ((n = await src.ReadAsync(buf, ct)) > 0)
            {
                read += n;
                if (read > maxBytes) throw new PrereqException("download.too_large", "Tệp tải về vượt quá giới hạn an toàn.");
                await dst.WriteAsync(buf.AsMemory(0, n), ct);
                if (Environment.TickCount64 - last > 250) { progress?.Report(new DownloadProgress(read, total)); last = Environment.TickCount64; }
            }
            progress?.Report(new DownloadProgress(read, total ?? read));
            if (total is > 0 && read != total) throw new PrereqException("download.truncated", "Tệp tải về bị cắt ngang.", true);
        }
        catch (HttpRequestException ex) { throw new PrereqException("download.network", ex.Message, true); }
        catch (IOException ex) { throw new PrereqException("download.io", ex.Message, true); }
    }

    public async Task<SignatureInfo> GetSignatureAsync(string path, CancellationToken ct)
    {
        var (_, o, timedOut, _) = await _ps.RunAsync(PrereqScripts.Signature, new Dictionary<string, string> { ["MW_FILE"] = path }, TimeSpan.FromMinutes(2), ct);
        if (timedOut) return new("Timeout", "");
        var line = o.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("MWSIG|", StringComparison.Ordinal));
        if (line is null) { _log.Warn("Get-AuthenticodeSignature không trả kết quả: " + Trim(o)); return new("Unknown", ""); }
        var p = line.Split('|', 3);
        return new(p[1], p.Length > 2 ? p[2] : "");
    }

    public Task<AppxResult> RegisterExistingAsync(CancellationToken ct) => RunAppxAsync(PrereqScripts.RegisterExisting, null, TimeSpan.FromMinutes(3), ct);

    public Task<AppxResult> InstallPackagesAsync(string bundlePath, IReadOnlyList<string> dependencyPaths, CancellationToken ct) =>
        RunAppxAsync(PrereqScripts.InstallPackages, new Dictionary<string, string> { ["MW_BUNDLE"] = bundlePath, ["MW_DEPS"] = string.Join('|', dependencyPaths) }, TimeSpan.FromMinutes(15), ct);

    public Task<AppxResult> RepairWithModuleAsync(CancellationToken ct) => RunAppxAsync(PrereqScripts.RepairWithModule, null, TimeSpan.FromMinutes(20), ct);

    private async Task<AppxResult> RunAppxAsync(string script, IReadOnlyDictionary<string, string>? env, TimeSpan timeout, CancellationToken ct)
    {
        var (exit, o, timedOut, cancelled) = await _ps.RunAsync(script, env, timeout, ct);
        if (cancelled) throw new OperationCanceledException(ct);
        if (timedOut) return new(false, null, $"PowerShell quá thời gian chờ ({timeout.TotalMinutes:0} phút).", AppxErrorKind.Unknown);
        var lines = o.Split('\n').Select(l => l.Trim()).ToList();
        if (lines.Any(l => l == "MWOK")) return AppxResult.Success();
        if (lines.FirstOrDefault(l => l.StartsWith("MWERR|", StringComparison.Ordinal)) is { } err)
        {
            var p = err.Split('|', 3);
            int? hr = int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var h) ? h : null;
            var msg = p.Length > 2 ? p[2] : "";
            return new(false, hr, msg, AppxErrors.Classify(hr, msg));
        }
        return new(false, null, $"PowerShell thoát mã {exit}: {Trim(o)}", AppxErrors.Classify(null, o));
    }

    private static string Trim(string s) => s.Length > 500 ? s[..500] : s;

    public void RefreshProcessPath()
    {
        try
        {
            var parts = new List<string>();
            foreach (var t in new[] { EnvironmentVariableTarget.Machine, EnvironmentVariableTarget.User })
                if (Environment.GetEnvironmentVariable("PATH", t) is { Length: > 0 } v) parts.AddRange(v.Split(';', StringSplitOptions.RemoveEmptyEntries));
            var wa = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps");
            if (!parts.Contains(wa, StringComparer.OrdinalIgnoreCase)) parts.Add(wa);
            Environment.SetEnvironmentVariable("PATH", string.Join(';', parts.Distinct(StringComparer.OrdinalIgnoreCase)));
        }
        catch (Exception ex) { _log.Warn("Không làm mới PATH: " + ex.Message); }
    }

    public async Task<WinGetProbe> ProbeWinGetAsync(CancellationToken ct)
    {
        string? installLocation = null;
        var details = new List<string>();
        for (var pass = 0; pass < 2; pass++)
        {
            foreach (var candidate in WinGetLocator.Candidates(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), installLocation))
            {
                if (candidate != "winget" && !File.Exists(candidate)) continue;
                var r = await _runner.RunAsync(candidate, ["--version"], ProbeTimeout, ct);
                if (r.ExitCode == 0 && WinGetLocator.LooksLikeVersion(r.StdOut, out var version))
                    return new(true, version, candidate, null);
                details.Add($"{(candidate == "winget" ? "winget" : Path.GetFileName(candidate))}: exit {r.ExitCode} {(r.TimedOut ? "(quá giờ) " : "")}{Trim(r.StdErr.Trim())}");
            }
            if (pass == 0 && OperatingSystem.IsWindows())
            {
                // Package registered but alias/PATH missing: locate its folder through PowerShell once.
                var (_, o, _, _) = await _ps.RunAsync(PrereqScripts.AppInstallerVersion, null, TimeSpan.FromSeconds(60), ct);
                var line = o.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("MWPKG|", StringComparison.Ordinal));
                var parts = line?.Split('|', 3);
                if (parts is { Length: 3 } && parts[2].Length > 0) installLocation = parts[2]; else break;
            }
        }
        return WinGetProbe.NotFound(string.Join("; ", details));
    }

    public string CreateTempDirectory()
    {
        var dir = Path.Combine(Path.GetTempPath(), "mw-prereq-" + Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(dir);
        return dir;
    }

    public void DeleteDirectory(string path) { if (Directory.Exists(path)) Directory.Delete(path, true); }
    public Task DelayAsync(TimeSpan delay, CancellationToken ct) => Task.Delay(delay, ct);
}
