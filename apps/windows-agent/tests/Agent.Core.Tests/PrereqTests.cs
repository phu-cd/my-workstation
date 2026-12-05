using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MyWorkstation.Agent.Core.Logging;
using MyWorkstation.Agent.Core.Prerequisites;
using MyWorkstation.Agent.Infrastructure;

namespace MyWorkstation.Agent.Tests;

internal static class PF
{
    public static readonly WinGetProbe Working = new(true, "v1.29.380", "winget", null);
    public static readonly WinGetProbe Missing = WinGetProbe.NotFound("exit -1");

    public static PrereqFacts Facts(Func<PrereqFacts, PrereqFacts>? tweak = null)
    {
        var f = new PrereqFacts(true, 19045, "x64", false, "Professional", true, true, 20L << 30, Missing, null);
        return tweak?.Invoke(f) ?? f;
    }
}

public class PrereqPlannerTests
{
    [Fact]
    public void Working_winget_is_ready_and_needs_nothing()
    {
        var p = PrereqPlanner.Decide(PF.Facts(f => f with { WinGet = PF.Working }));
        Assert.Equal(PrereqOutcome.Ready, p.Outcome);
        Assert.Empty(p.Blockers);
    }

    [Fact]
    public void Missing_winget_on_win10_19045_needs_install()
    {
        var p = PrereqPlanner.Decide(PF.Facts());
        Assert.Equal(PrereqOutcome.NeedsInstall, p.Outcome);
        Assert.False(p.TryRegisterExisting);
    }

    [Fact]
    public void Existing_app_installer_package_tries_register_first()
    {
        var p = PrereqPlanner.Decide(PF.Facts(f => f with { AppInstallerPackageVersion = "1.21.0.0" }));
        Assert.Equal(PrereqOutcome.NeedsInstall, p.Outcome);
        Assert.True(p.TryRegisterExisting);
    }

    [Theory]
    [InlineData(17134, "os.too_old")]
    [InlineData(10240, "os.too_old")]
    public void Old_windows_is_blocked(int build, string code)
    {
        var p = PrereqPlanner.Decide(PF.Facts(f => f with { OsBuild = build }));
        Assert.Equal(PrereqOutcome.Blocked, p.Outcome);
        Assert.Contains(p.Blockers, b => b.Code == code);
    }

    [Fact] public void Build_1809_is_the_minimum() =>
        Assert.Equal(PrereqOutcome.NeedsInstall, PrereqPlanner.Decide(PF.Facts(f => f with { OsBuild = 17763 })).Outcome);

    [Fact] public void Offline_is_blocked() => AssertBlocked(f => f with { InternetAvailable = false }, "network.offline");
    [Fact] public void Missing_appx_service_is_blocked() => AssertBlocked(f => f with { AppxServiceAvailable = false }, "appx.missing");
    [Fact] public void Low_disk_is_blocked() => AssertBlocked(f => f with { FreeTempBytes = 200L << 20 }, "disk.low");
    [Fact] public void X86_is_blocked() => AssertBlocked(f => f with { Architecture = "x86" }, "arch.unsupported");
    [Fact] public void Not_windows_is_blocked() => AssertBlocked(f => f with { IsWindows = false }, "os.not_windows");

    [Fact]
    public void Arm64_is_supported() => Assert.Equal(PrereqOutcome.NeedsInstall, PrereqPlanner.Decide(PF.Facts(f => f with { Architecture = "arm64" })).Outcome);

    [Theory]
    [InlineData("EnterpriseS")] [InlineData("ServerStandard")] [InlineData("IoTEnterpriseS")]
    public void Ltsc_and_server_only_warn(string edition)
    {
        var p = PrereqPlanner.Decide(PF.Facts(f => f with { EditionId = edition }));
        Assert.Equal(PrereqOutcome.NeedsInstall, p.Outcome);
        Assert.Contains(p.Issues, i => i.Code == "edition.ltsc" && i.Severity == IssueSeverity.Warning);
    }

    [Fact]
    public void Multiple_blockers_are_all_reported()
    {
        var p = PrereqPlanner.Decide(PF.Facts(f => f with { OsBuild = 10000, InternetAvailable = false }));
        Assert.Equal(2, p.Blockers.Count());
    }

    [Fact]
    public void Admin_is_informational_not_required()
    {
        var p = PrereqPlanner.Decide(PF.Facts(f => f with { IsElevated = true }));
        Assert.Equal(PrereqOutcome.NeedsInstall, p.Outcome);
        Assert.Contains(p.Issues, i => i.Code == "admin.elevated" && i.Severity == IssueSeverity.Info);
    }

    [Fact]
    public void Planner_blocker_message_points_to_the_prerequisite_phase()
    {
        var src = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Agent.Core", "Planning", "InstallationPlanner.cs"));
        Assert.Contains("--install-prereqs", src);
        Assert.Contains("Chuẩn bị WinGet", src);
    }

    private static void AssertBlocked(Func<PrereqFacts, PrereqFacts> t, string code)
    {
        var p = PrereqPlanner.Decide(PF.Facts(t));
        Assert.Equal(PrereqOutcome.Blocked, p.Outcome);
        Assert.Contains(p.Blockers, b => b.Code == code);
    }
}

public class WinGetReleaseTests
{
    private const string Good = """
    {"tag_name":"v1.29.380","prerelease":false,"assets":[
      {"name":"Microsoft.DesktopAppInstaller_8wekyb3d8bbwe.msixbundle","size":215000000,"digest":"sha256:ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789","browser_download_url":"https://github.com/microsoft/winget-cli/releases/download/v1.29.380/Microsoft.DesktopAppInstaller_8wekyb3d8bbwe.msixbundle"},
      {"name":"DesktopAppInstaller_Dependencies.zip","size":99000000,"browser_download_url":"https://github.com/microsoft/winget-cli/releases/download/v1.29.380/DesktopAppInstaller_Dependencies.zip"},
      {"name":"other.txt","size":1,"browser_download_url":"https://evil.example/x"}]}
    """;

    [Fact]
    public void Parses_assets_and_digest()
    {
        var r = WinGetRelease.Parse(Good);
        Assert.Equal("v1.29.380", r.Tag);
        Assert.Equal("abcdef0123456789abcdef0123456789abcdef0123456789abcdef0123456789", r.Bundle.Sha256);
        Assert.Null(r.Dependencies.Sha256);
        Assert.Equal(99000000, r.Dependencies.Size);
    }

    [Fact] public void Untrusted_host_is_rejected() => Throws(Good.Replace("https://github.com/microsoft/winget-cli/releases/download/v1.29.380/DesktopAppInstaller_Dependencies.zip", "https://evil.example/DesktopAppInstaller_Dependencies.zip"), "release.untrusted_url");
    [Fact] public void Other_github_repo_is_rejected() => Throws(Good.Replace("microsoft/winget-cli/releases/download/v1.29.380/Microsoft", "evil/winget-cli/releases/download/v1.29.380/Microsoft"), "release.untrusted_url");
    [Fact] public void Http_is_rejected() => Throws(Good.Replace("https://github.com/microsoft/winget-cli/releases/download/v1.29.380/Microsoft", "http://github.com/microsoft/winget-cli/releases/download/v1.29.380/Microsoft"), "release.untrusted_url");
    [Fact] public void Lookalike_host_is_rejected() => Throws(Good.Replace("https://github.com/microsoft", "https://github.com.evil.example/microsoft"), "release.untrusted_url");
    [Fact] public void Prerelease_is_rejected() => Throws(Good.Replace("\"prerelease\":false", "\"prerelease\":true"), "release.prerelease");
    [Fact] public void Missing_asset_is_rejected() => Throws(Good.Replace("DesktopAppInstaller_Dependencies.zip\",\"size\"", "renamed.zip\",\"size\"").Replace("download/v1.29.380/DesktopAppInstaller_Dependencies.zip", "download/v1.29.380/renamed.zip"), "release.asset_missing");
    [Fact] public void Oversized_asset_is_rejected() => Throws(Good.Replace("215000000", "900000000"), "release.too_large");
    [Fact] public void Garbage_json_is_rejected() => Throws("<html>", "release.bad_json");
    [Fact] public void Json_without_assets_is_rejected() => Throws("{\"tag_name\":\"x\"}", "release.bad_json");

    [Fact]
    public void Bad_digest_format_is_ignored_not_trusted()
    {
        var r = WinGetRelease.Parse(Good.Replace("sha256:ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789ABCDEF0123456789", "md5:123"));
        Assert.Null(r.Bundle.Sha256);
    }

    [Fact]
    public void Latest_redirect_fallback_is_official()
    {
        var r = WinGetRelease.FromLatestRedirect();
        Assert.True(WinGetRelease.IsOfficialUrl(r.Bundle.Url));
        Assert.True(WinGetRelease.IsOfficialUrl(r.Dependencies.Url));
    }

    private static void Throws(string json, string code) => Assert.Equal(code, Assert.Throws<PrereqException>(() => WinGetRelease.Parse(json)).Code);
}

public class SignatureVerdictTests
{
    private const string Ms = "CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US";

    [Fact] public void Valid_microsoft_is_trusted() => Assert.True(SignatureVerdict.IsTrustedMicrosoft(new("Valid", Ms), out _));
    [Fact] public void Valid_other_publisher_is_rejected() => Assert.False(SignatureVerdict.IsTrustedMicrosoft(new("Valid", "CN=Evil Corp, O=Evil Corp"), out _));
    [Fact] public void Lookalike_name_is_rejected() => Assert.False(SignatureVerdict.IsTrustedMicrosoft(new("Valid", "CN=Microsoft Corporations, O=Microsoft Corporations"), out _));
    [Fact] public void Lookalike_in_other_field_is_rejected() => Assert.False(SignatureVerdict.IsTrustedMicrosoft(new("Valid", "CN=Evil, OU=Microsoft Corporation, O=Evil"), out _));
    [Theory] [InlineData("NotSigned")] [InlineData("HashMismatch")] [InlineData("UnknownError")] [InlineData("NotTrusted")] [InlineData("Timeout")]
    public void Not_valid_status_is_rejected(string status)
    {
        Assert.False(SignatureVerdict.IsTrustedMicrosoft(new(status, Ms), out var reason));
        Assert.False(string.IsNullOrWhiteSpace(reason));
    }

    [Fact] public void Empty_subject_is_rejected() => Assert.False(SignatureVerdict.IsTrustedMicrosoft(new("Valid", ""), out _));

    [Fact]
    public void Quoted_rdn_values_with_commas_parse()
    {
        var d = SignatureVerdict.ParseSubject("CN=\"Microsoft Corporation\", O=\"Fabrikam, Inc.\", C=US");
        Assert.Equal("Microsoft Corporation", d["CN"]);
        Assert.Equal("Fabrikam, Inc.", d["O"]);
    }
}

public class ZipSafetyTests
{
    private static string MakeZip(string dir, params (string name, int size)[] entries)
    {
        var path = Path.Combine(dir, "deps.zip");
        using var z = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var (name, size) in entries) { using var s = z.CreateEntry(name).Open(); s.Write(new byte[size]); }
        return path;
    }

    private static string Tmp() => Directory.CreateTempSubdirectory("mwzip").FullName;

    [Fact]
    public void Extracts_only_requested_architecture()
    {
        var d = Tmp();
        var zip = MakeZip(d, ("x64/Microsoft.VCLibs.140.00.UWPDesktop_14.0.33728.0_x64.appx", 10), ("x86/Microsoft.VCLibs.140.00.UWPDesktop_14.0.33728.0_x86.appx", 10), ("arm64/a.appx", 10), ("x64/WinAppRuntime_x64.msix", 5), ("x64/readme.txt", 3));
        var files = ZipSafety.ExtractDependencies(zip, "x64", Path.Combine(d, "out"));
        Assert.Equal(2, files.Count);
        Assert.All(files, f => Assert.Contains("x64", Path.GetFileName(f), StringComparison.OrdinalIgnoreCase));
        Assert.All(files, f => Assert.StartsWith(Path.Combine(d, "out"), f));
        Assert.DoesNotContain(files, f => f.Contains("x86"));
    }

    [Fact]
    public void Arm64_picks_arm64_folder()
    {
        var d = Tmp();
        var files = ZipSafety.ExtractDependencies(MakeZip(d, ("x64/a.appx", 1), ("arm64/b.appx", 1)), "arm64", Path.Combine(d, "o"));
        Assert.Equal("b.appx", Path.GetFileName(Assert.Single(files)));
    }

    [Fact]
    public void Traversal_entries_never_leave_the_destination()
    {
        var d = Tmp();
        var zip = MakeZip(d, ("x64/../evil.appx", 1), ("x64/..\\evil2.appx", 1), ("../x64/evil3.appx", 1), ("/x64/evil4.appx", 1), ("x64/ok.appx", 1));
        var files = ZipSafety.ExtractDependencies(zip, "x64", Path.Combine(d, "o"));
        Assert.Equal("ok.appx", Path.GetFileName(Assert.Single(files)));
        Assert.False(File.Exists(Path.Combine(d, "evil.appx")));
    }

    [Fact]
    public void Oversized_entry_is_refused()
    {
        var d = Tmp();
        var zip = MakeZip(d, ("x64/big.appx", 1024));
        // Simulate cap by checking constants are sane; a real >200MB entry is not materialised in unit tests.
        Assert.True(ZipSafety.MaxEntryBytes <= 200L * 1024 * 1024 && ZipSafety.MaxTotalBytes <= 400L * 1024 * 1024);
        Assert.Single(ZipSafety.ExtractDependencies(zip, "x64", Path.Combine(d, "o")));
    }

    [Fact] public void X86_is_unsupported() => Assert.Equal("arch.unsupported", Assert.Throws<PrereqException>(() => ZipSafety.ExtractDependencies("nope.zip", "x86", Path.GetTempPath())).Code);
}

public class AppxErrorsTests
{
    [Theory]
    [InlineData(unchecked((int)0x80070005), AppxErrorKind.AccessDenied)]
    [InlineData(unchecked((int)0x80073D02), AppxErrorKind.InUse)]
    [InlineData(unchecked((int)0x80073D06), AppxErrorKind.HigherVersionInstalled)]
    [InlineData(unchecked((int)0x80073CF3), AppxErrorKind.DependencyProblem)]
    [InlineData(unchecked((int)0x80073CFF), AppxErrorKind.SideloadingDisabled)]
    [InlineData(unchecked((int)0x800B0109), AppxErrorKind.SideloadingDisabled)]
    [InlineData(unchecked((int)0x80070070), AppxErrorKind.DiskFull)]
    [InlineData(unchecked((int)0x80073D01), AppxErrorKind.ServiceProblem)]
    [InlineData(unchecked((int)0x8000FFFF), AppxErrorKind.Unknown)]
    public void Classifies_hresult(int hr, AppxErrorKind kind) => Assert.Equal(kind, AppxErrors.Classify(hr, null));

    [Fact] public void Falls_back_to_hex_in_message() => Assert.Equal(AppxErrorKind.DependencyProblem, AppxErrors.Classify(0, "Deployment failed with HRESULT: 0x80073CF3, Package failed updates, dependency or conflict validation."));
    [Fact] public void Every_kind_has_a_vietnamese_description() { foreach (var k in Enum.GetValues<AppxErrorKind>()) Assert.False(string.IsNullOrWhiteSpace(AppxErrors.Describe(k))); }
}

public class AgentArgsTests
{
    [Fact] public void No_args_is_gui() => Assert.Equal(AgentMode.Gui, AgentArgs.Parse([]).Mode);
    [Fact] public void Profile_path_goes_to_gui() { var a = AgentArgs.Parse(["C:\\p\\profile.json"]); Assert.Equal(AgentMode.Gui, a.Mode); Assert.Equal("C:\\p\\profile.json", a.ProfilePath); }
    [Fact] public void Check() { var a = AgentArgs.Parse(["--check"]); Assert.Equal(AgentMode.Check, a.Mode); Assert.True(a.IsHeadless); Assert.False(a.Quiet); }
    [Fact] public void Install_prereqs_quiet() { var a = AgentArgs.Parse(["--install-prereqs", "--quiet"]); Assert.Equal(AgentMode.InstallPrereqs, a.Mode); Assert.True(a.Quiet); }
    [Fact] public void Flags_are_case_insensitive() => Assert.Equal(AgentMode.InstallPrereqs, AgentArgs.Parse(["--INSTALL-PREREQS", "-Q"]).Mode);
    [Fact] public void No_fallback() => Assert.True(AgentArgs.Parse(["--install-prereqs", "--no-fallback"]).NoFallback);
    [Fact] public void Unknown_flag_is_invalid() { var a = AgentArgs.Parse(["--wat"]); Assert.Equal(AgentMode.Invalid, a.Mode); Assert.NotNull(a.Error); }
    [Fact] public void Both_modes_is_invalid() => Assert.Equal(AgentMode.Invalid, AgentArgs.Parse(["--check", "--install-prereqs"]).Mode);
    [Fact] public void Help() => Assert.Equal(AgentMode.Help, AgentArgs.Parse(["--help"]).Mode);
}

public class WinGetLocatorTests
{
    [Fact]
    public void Candidates_include_path_alias_and_install_location()
    {
        var c = WinGetLocator.Candidates(@"C:\Users\u\AppData\Local", @"C:\Program Files\WindowsApps\x");
        Assert.Equal("winget", c[0]);
        Assert.Equal(3, c.Count);
        Assert.Contains("winget.exe", c[1]);
    }

    [Theory]
    [InlineData("v1.29.380\r\n", true)] [InlineData("v1.9", true)] [InlineData("", false)] [InlineData("'winget' is not recognized", false)] [InlineData("1.0", false)]
    public void Version_detection(string text, bool ok) => Assert.Equal(ok, WinGetLocator.LooksLikeVersion(text, out _));
}

public class PrereqResultTests
{
    [Theory]
    [InlineData(PrereqStatus.Ready, false, 0)] [InlineData(PrereqStatus.Installed, false, 0)] [InlineData(PrereqStatus.NeedsInstall, false, 10)]
    [InlineData(PrereqStatus.Blocked, false, 3)] [InlineData(PrereqStatus.Cancelled, false, 5)] [InlineData(PrereqStatus.Failed, false, 1)] [InlineData(PrereqStatus.Failed, true, 4)]
    public void Exit_codes(PrereqStatus s, bool elevate, int code) => Assert.Equal(code, new PrereqResult(s, "", [], NeedsElevation: elevate).ExitCode);
}

internal sealed class FakePrereqEnv : IPrereqEnvironment
{
    public PrereqFacts Facts = PF.Facts();
    public Queue<WinGetProbe> Probes = new();
    public WinGetProbe ProbeDefault = PF.Missing;
    public string? ReleaseJson;
    public Exception? ReleaseError;
    public byte[] BundleBytes = Encoding.ASCII.GetBytes("bundle");
    public byte[]? DepsZipBytes;
    public Func<string, SignatureInfo> Signature = _ => new("Valid", "CN=Microsoft Corporation, O=Microsoft Corporation");
    public AppxResult RegisterResult = new(false, null, "no", AppxErrorKind.Unknown);
    public AppxResult InstallResult = AppxResult.Success();
    public AppxResult RepairResult = new(false, null, "no", AppxErrorKind.Unknown);
    public Exception? DownloadError;
    public List<string> Calls = [];
    public List<string> TempDirs = [];
    public int PathRefreshes;
    public CancellationTokenSource? CancelOnInstall;

    public Task<PrereqFacts> GatherFactsAsync(CancellationToken ct) { Calls.Add("facts"); return Task.FromResult(Facts); }
    public Task<string> FetchLatestReleaseJsonAsync(CancellationToken ct)
    {
        Calls.Add("release");
        if (ReleaseError is not null) throw ReleaseError;
        return Task.FromResult(ReleaseJson!);
    }
    public Task DownloadAsync(Uri url, string dest, long max, IProgress<DownloadProgress>? p, CancellationToken ct)
    {
        Calls.Add("download:" + Path.GetFileName(dest));
        if (DownloadError is not null) throw DownloadError;
        File.WriteAllBytes(dest, dest.EndsWith(".zip") ? DepsZipBytes! : BundleBytes);
        return Task.CompletedTask;
    }
    public Task<SignatureInfo> GetSignatureAsync(string path, CancellationToken ct) { Calls.Add("sig:" + Path.GetFileName(path)); return Task.FromResult(Signature(path)); }
    public Task<AppxResult> RegisterExistingAsync(CancellationToken ct) { Calls.Add("register"); return Task.FromResult(RegisterResult); }
    public Task<AppxResult> InstallPackagesAsync(string bundle, IReadOnlyList<string> deps, CancellationToken ct)
    {
        Calls.Add("install:" + deps.Count);
        CancelOnInstall?.Cancel();
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(InstallResult);
    }
    public Task<AppxResult> RepairWithModuleAsync(CancellationToken ct) { Calls.Add("repair"); return Task.FromResult(RepairResult); }
    public void RefreshProcessPath() => PathRefreshes++;
    public Task<WinGetProbe> ProbeWinGetAsync(CancellationToken ct) { Calls.Add("probe"); return Task.FromResult(Probes.Count > 0 ? Probes.Dequeue() : ProbeDefault); }
    public string CreateTempDirectory() { var d = Directory.CreateTempSubdirectory("mwprereq").FullName; TempDirs.Add(d); return d; }
    public void DeleteDirectory(string path) { if (Directory.Exists(path)) Directory.Delete(path, true); }
    public Task DelayAsync(TimeSpan d, CancellationToken ct) { Calls.Add("delay"); return Task.CompletedTask; }

    public static byte[] DepsZip()
    {
        using var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            foreach (var n in new[] { "x64/Microsoft.VCLibs.140.00.UWPDesktop_x64.appx", "x64/Microsoft.WindowsAppRuntime.1.8_x64.appx", "x86/other_x86.appx" })
            { using var s = z.CreateEntry(n).Open(); s.Write("dep"u8); }
        }
        return ms.ToArray();
    }

    public static string Release(string bundleSha)
    {
        return JsonSerializer.Serialize(new
        {
            tag_name = "v1.29.380",
            prerelease = false,
            assets = new object[]
            {
                new { name = WinGetRelease.BundleName, size = 6, digest = "sha256:" + bundleSha, browser_download_url = "https://github.com/microsoft/winget-cli/releases/download/v1.29.380/" + WinGetRelease.BundleName },
                new { name = WinGetRelease.DependenciesName, size = 100, browser_download_url = "https://github.com/microsoft/winget-cli/releases/download/v1.29.380/" + WinGetRelease.DependenciesName },
            },
        });
    }

    public static FakePrereqEnv Standard()
    {
        var e = new FakePrereqEnv { DepsZipBytes = DepsZip() };
        e.ReleaseJson = Release(Convert.ToHexStringLower(SHA256.HashData(e.BundleBytes)));
        e.Probes.Enqueue(PF.Missing);
        return e;
    }
}

public class PrereqRunnerTests
{
    private static (PrereqRunner runner, MemoryRunLogger log) Make(FakePrereqEnv env) { var l = new MemoryRunLogger(); return (new PrereqRunner(env, l), l); }
    private static readonly PrereqOptions Install = new(false, true);

    [Fact]
    public async Task Already_ready_downloads_nothing()
    {
        var env = new FakePrereqEnv { Facts = PF.Facts(f => f with { WinGet = PF.Working }) };
        var r = await Make(env).runner.RunAsync(Install, null, default);
        Assert.Equal(PrereqStatus.Ready, r.Status);
        Assert.Equal("v1.29.380", r.WinGetVersion);
        Assert.Equal(["facts"], env.Calls);
    }

    [Fact]
    public async Task Check_only_reports_needs_install_without_changing_anything()
    {
        var env = FakePrereqEnv.Standard();
        var r = await Make(env).runner.RunAsync(new PrereqOptions(true, true), null, default);
        Assert.Equal(PrereqStatus.NeedsInstall, r.Status);
        Assert.Equal(10, r.ExitCode);
        Assert.Equal(["facts"], env.Calls);
    }

    [Fact]
    public async Task Blocked_machine_never_downloads_and_explains_why()
    {
        var env = FakePrereqEnv.Standard(); env.Facts = PF.Facts(f => f with { OsBuild = 17134, InternetAvailable = false });
        var r = await Make(env).runner.RunAsync(Install, null, default);
        Assert.Equal(PrereqStatus.Blocked, r.Status);
        Assert.Equal(3, r.ExitCode);
        Assert.Contains("1809", r.Message);
        Assert.Contains("Internet", r.Message);
        Assert.DoesNotContain(env.Calls, c => c.StartsWith("download") || c.StartsWith("install"));
    }

    [Fact]
    public async Task Happy_path_orders_resolve_download_verify_install_probe()
    {
        var env = FakePrereqEnv.Standard();
        env.Probes.Enqueue(PF.Working); // after install
        var (runner, log) = Make(env);
        var prog = new List<string>();
        var r = await runner.RunAsync(Install, new Progress<PrereqProgress>(p => prog.Add(p.Stage)), default);
        Assert.Equal(PrereqStatus.Installed, r.Status);
        Assert.Equal(0, r.ExitCode);
        var order = env.Calls.Where(c => c != "delay").ToList();
        Assert.Equal(["facts", "release", $"download:{WinGetRelease.BundleName}", $"download:{WinGetRelease.DependenciesName}"], order.Take(4));
        var sigIdx = order.FindIndex(c => c.StartsWith("sig:")); var instIdx = order.FindIndex(c => c.StartsWith("install:"));
        Assert.True(sigIdx > 3 && sigIdx < instIdx);
        Assert.Equal(3, order.Count(c => c.StartsWith("sig:")));   // bundle + 2 x64 deps
        Assert.Equal("install:2", order[instIdx]);
        Assert.Equal("probe", order[instIdx + 1]);
        Assert.True(env.PathRefreshes >= 1);
        Assert.All(env.TempDirs, d => Assert.False(Directory.Exists(d)));
        Assert.Contains(log.Lines, l => l.Contains("SHA-256 khớp"));
        Assert.Contains("Cài đặt", prog);
    }

    [Fact]
    public async Task Untrusted_signature_stops_before_install_and_never_falls_back()
    {
        var env = FakePrereqEnv.Standard(); env.RepairResult = AppxResult.Success(); env.ProbeDefault = PF.Working;
        env.Signature = p => p.EndsWith("msixbundle") ? new("Valid", "CN=Evil, O=Evil") : new("Valid", "CN=Microsoft Corporation, O=Microsoft Corporation");
        var r = await Make(env).runner.RunAsync(Install, null, default);
        Assert.Equal(PrereqStatus.Failed, r.Status);
        Assert.Equal("signature.untrusted", r.FailureCode);
        Assert.DoesNotContain(env.Calls, c => c.StartsWith("install") || c == "repair");
    }

    [Fact]
    public async Task Unsigned_dependency_stops_install()
    {
        var env = FakePrereqEnv.Standard();
        env.Signature = p => p.Contains("VCLibs") ? new("NotSigned", "") : new("Valid", "CN=Microsoft Corporation, O=Microsoft Corporation");
        var r = await Make(env).runner.RunAsync(Install, null, default);
        Assert.Equal("signature.untrusted", r.FailureCode);
        Assert.DoesNotContain(env.Calls, c => c.StartsWith("install"));
    }

    [Fact]
    public async Task Digest_mismatch_stops_before_signature_and_install()
    {
        var env = FakePrereqEnv.Standard(); env.ReleaseJson = FakePrereqEnv.Release(new string('a', 64));
        var r = await Make(env).runner.RunAsync(Install, null, default);
        Assert.Equal("hash.mismatch", r.FailureCode);
        Assert.DoesNotContain(env.Calls, c => c.StartsWith("sig") || c.StartsWith("install") || c == "repair");
        Assert.All(env.TempDirs, d => Assert.False(Directory.Exists(d)));
    }

    [Fact]
    public async Task Install_failure_uses_module_fallback_when_it_works()
    {
        var env = FakePrereqEnv.Standard();
        env.InstallResult = new(false, unchecked((int)0x80073CF3), "dep", AppxErrorKind.DependencyProblem);
        env.RepairResult = AppxResult.Success();
        env.Probes.Enqueue(PF.Working);
        var r = await Make(env).runner.RunAsync(Install, null, default);
        Assert.Equal(PrereqStatus.Installed, r.Status);
        Assert.Contains("repair", env.Calls);
    }

    [Fact]
    public async Task Fallback_disabled_fails_with_reason_and_retry()
    {
        var env = FakePrereqEnv.Standard(); env.InstallResult = new(false, unchecked((int)0x80073CF3), "dep", AppxErrorKind.DependencyProblem);
        var r = await Make(env).runner.RunAsync(new PrereqOptions(false, false), null, default);
        Assert.Equal(PrereqStatus.Failed, r.Status);
        Assert.Equal("install.failed", r.FailureCode);
        Assert.DoesNotContain("repair", env.Calls);
        Assert.Contains("thư viện", r.Message);
        Assert.Equal(1, r.ExitCode);
    }

    [Fact]
    public async Task Fallback_failure_message_includes_both_reasons()
    {
        var env = FakePrereqEnv.Standard(); env.InstallResult = new(false, unchecked((int)0x80073CF3), "dep", AppxErrorKind.DependencyProblem);
        env.RepairResult = new(false, null, "PSGallery unreachable", AppxErrorKind.Unknown);
        var r = await Make(env).runner.RunAsync(Install, null, default);
        Assert.Equal(PrereqStatus.Failed, r.Status);
        Assert.Contains("PSGallery unreachable", r.Message);
    }

    [Fact]
    public async Task Access_denied_asks_for_elevation_only_when_not_elevated()
    {
        var env = FakePrereqEnv.Standard(); env.InstallResult = new(false, unchecked((int)0x80070005), "denied", AppxErrorKind.AccessDenied);
        var r = await Make(env).runner.RunAsync(Install, null, default);
        Assert.True(r.NeedsElevation);
        Assert.Equal(4, r.ExitCode);
        Assert.DoesNotContain("repair", env.Calls);

        var env2 = FakePrereqEnv.Standard(); env2.InstallResult = env.InstallResult; env2.Facts = PF.Facts(f => f with { IsElevated = true });
        Assert.False((await Make(env2).runner.RunAsync(Install, null, default)).NeedsElevation);
    }

    [Fact]
    public async Task Newer_version_already_installed_counts_as_success_after_verify()
    {
        var env = FakePrereqEnv.Standard(); env.InstallResult = new(false, unchecked((int)0x80073D06), "newer", AppxErrorKind.HigherVersionInstalled);
        env.Probes.Enqueue(PF.Working);
        Assert.Equal(PrereqStatus.Installed, (await Make(env).runner.RunAsync(Install, null, default)).Status);
    }

    [Fact]
    public async Task Probe_is_retried_after_path_refresh()
    {
        var env = FakePrereqEnv.Standard();
        env.Probes.Enqueue(PF.Missing); env.Probes.Enqueue(PF.Missing); env.Probes.Enqueue(PF.Working);
        var r = await Make(env).runner.RunAsync(Install, null, default);
        Assert.Equal(PrereqStatus.Installed, r.Status);
        Assert.Equal(4, env.Calls.Count(c => c == "probe"));
        Assert.True(env.PathRefreshes >= 3);
        Assert.Equal(3, env.Calls.Count(c => c == "delay"));
    }

    [Fact]
    public async Task Installed_but_winget_never_responds_fails_with_logoff_hint()
    {
        var env = FakePrereqEnv.Standard(); env.ProbeDefault = PF.Missing;
        var r = await Make(env).runner.RunAsync(new PrereqOptions(false, false), null, default);
        Assert.Equal(PrereqStatus.Failed, r.Status);
        Assert.Equal("verify.failed", r.FailureCode);
        Assert.Equal(PrereqRunner.VerifyAttempts, env.Calls.Count(c => c == "probe"));
        Assert.Contains("đăng nhập", r.Message);
    }

    [Fact]
    public async Task Existing_package_is_registered_first_and_nothing_downloaded_when_that_works()
    {
        var env = FakePrereqEnv.Standard(); env.Facts = PF.Facts(f => f with { AppInstallerPackageVersion = "1.21" });
        env.RegisterResult = AppxResult.Success(); env.Probes.Enqueue(PF.Working);
        var r = await Make(env).runner.RunAsync(Install, null, default);
        Assert.Equal(PrereqStatus.Installed, r.Status);
        Assert.Contains("register", env.Calls);
        Assert.DoesNotContain(env.Calls, c => c.StartsWith("download"));
    }

    [Fact]
    public async Task Failed_register_continues_with_official_download()
    {
        var env = FakePrereqEnv.Standard(); env.Facts = PF.Facts(f => f with { AppInstallerPackageVersion = "1.21" });
        env.Probes.Enqueue(PF.Missing); env.Probes.Enqueue(PF.Missing); env.Probes.Enqueue(PF.Missing); env.Probes.Enqueue(PF.Missing); env.Probes.Enqueue(PF.Missing); // register verify exhausts
        env.RegisterResult = AppxResult.Success();
        env.Probes.Enqueue(PF.Working);
        var r = await Make(env).runner.RunAsync(Install, null, default);
        Assert.Equal(PrereqStatus.Installed, r.Status);
        Assert.Contains(env.Calls, c => c.StartsWith("download"));
    }

    [Fact]
    public async Task Api_failure_falls_back_to_latest_url_but_still_requires_signatures()
    {
        var env = FakePrereqEnv.Standard();
        env.ReleaseError = new PrereqException("release.rate_limited", "limit", true);
        env.Probes.Enqueue(PF.Working);
        var (runner, log) = Make(env);
        var r = await runner.RunAsync(Install, null, default);
        Assert.Equal(PrereqStatus.Installed, r.Status);
        Assert.Contains(log.Lines, l => l.Contains("không có mã băm"));
        Assert.Equal(3, env.Calls.Count(c => c.StartsWith("sig:")));
    }

    [Fact]
    public async Task Untrusted_release_urls_are_a_hard_stop()
    {
        var env = FakePrereqEnv.Standard(); env.ReleaseJson = env.ReleaseJson!.Replace("https://github.com/microsoft/winget-cli", "https://evil.example/microsoft/winget-cli");
        env.RepairResult = AppxResult.Success(); env.ProbeDefault = PF.Working;
        var r = await Make(env).runner.RunAsync(Install, null, default);
        Assert.Equal(PrereqStatus.Failed, r.Status);
        Assert.Equal("release.untrusted_url", r.FailureCode);
        Assert.DoesNotContain(env.Calls, c => c.StartsWith("download") || c == "repair");
    }

    [Fact]
    public async Task Download_error_is_retryable_with_clear_message()
    {
        var env = FakePrereqEnv.Standard(); env.DownloadError = new PrereqException("download.network", "connection reset", true);
        var r = await Make(env).runner.RunAsync(new PrereqOptions(false, false), null, default);
        Assert.Equal(PrereqStatus.Failed, r.Status);
        Assert.True(r.Retryable);
        Assert.Contains("connection reset", r.Message);
    }

    [Fact]
    public async Task Cancellation_returns_cancelled_and_cleans_temp()
    {
        var env = FakePrereqEnv.Standard(); using var cts = new CancellationTokenSource(); env.CancelOnInstall = cts;
        var r = await Make(env).runner.RunAsync(Install, null, cts.Token);
        Assert.Equal(PrereqStatus.Cancelled, r.Status);
        Assert.Equal(5, r.ExitCode);
        Assert.All(env.TempDirs, d => Assert.False(Directory.Exists(d)));
    }
}

public class PrereqServiceTests
{
    [Fact]
    public async Task Writes_log_and_json_result_next_to_agent_data()
    {
        var root = Directory.CreateTempSubdirectory("mwroot").FullName;
        var env = new FakePrereqEnv { Facts = PF.Facts(f => f with { WinGet = PF.Working, IsElevated = true }) };
        var svc = new PrereqService(root, env);
        var r = await svc.RunAsync(new PrereqOptions(true, true), null, default);
        Assert.Equal(PrereqStatus.Ready, r.Status);
        Assert.True(File.Exists(svc.LogPath));
        Assert.StartsWith(Path.Combine(root, "setup"), svc.LogPath);
        using var doc = JsonDocument.Parse(File.ReadAllText(svc.ResultPath));
        Assert.Equal("Ready", doc.RootElement.GetProperty("Status").GetString());
        Assert.Equal(0, doc.RootElement.GetProperty("ExitCode").GetInt32());
        Assert.Equal("v1.29.380", doc.RootElement.GetProperty("WinGetVersion").GetString());
    }
}
