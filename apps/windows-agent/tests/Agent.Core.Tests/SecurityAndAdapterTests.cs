using MyWorkstation.Agent.Core.Abstractions;
using MyWorkstation.Agent.Core.Catalog;
using MyWorkstation.Agent.Core.Logging;
using MyWorkstation.Agent.Core.Models;
using MyWorkstation.Agent.Installers;

namespace MyWorkstation.Agent.Tests;

public class WinGetAdapterTests
{
    private static CatalogApp App(string pkg, string? scope = null) => new("x", "X", "desktop_app", "winget", pkg, true, false, scope, "https://x", null);

    [Fact]
    public void Install_arguments_are_a_fixed_template()
    {
        Assert.Equal(
            ["install", "--id", "7zip.7zip", "--exact", "--source", "winget", "--silent", "--disable-interactivity", "--accept-source-agreements", "--accept-package-agreements"],
            WinGetAdapter.InstallArguments("7zip.7zip", null, acceptPackageAgreements: true));
        Assert.Equal(["--scope", "user"], WinGetAdapter.InstallArguments("Microsoft.VisualStudioCode", "user", true).TakeLast(2));
    }

    [Fact]
    public void Package_agreements_are_not_accepted_on_the_users_behalf()
    {
        Assert.DoesNotContain("--accept-package-agreements", WinGetAdapter.InstallArguments("7zip.7zip", null, acceptPackageAgreements: false));
    }

    [Theory]
    [InlineData("7zip.7zip & calc")]
    [InlineData("7zip.7zip; rm -rf /")]
    [InlineData("--override")]
    [InlineData("a\"b")]
    [InlineData("pkg|evil")]
    [InlineData("")]
    public void Unsafe_package_ids_are_refused(string pkg)
    {
        Assert.Throws<ArgumentException>(() => WinGetAdapter.InstallArguments(pkg, null, true));
        Assert.False(new WinGetAdapter(new FakeWinGet()).CanHandle(App(pkg)));
    }

    [Fact]
    public async Task Only_winget_is_ever_executed()
    {
        var fake = new FakeWinGet();
        var a = new WinGetAdapter(fake);
        await a.DetectAsync(App("Git.Git"), default);
        await a.InstallAsync(App("Git.Git"), new InstallContext(true, TimeSpan.FromSeconds(5), _ => { }), default);
        Assert.All(fake.Calls, c => Assert.Equal("winget", c.File));
        Assert.Equal(["list", "install"], fake.Calls.Select(c => c.Args[0]));
    }

    [Fact]
    public async Task Detection_states()
    {
        var fake = new FakeWinGet();
        var a = new WinGetAdapter(fake);
        Assert.Equal(DetectionState.NotInstalled, (await a.DetectAsync(App("Git.Git"), default)).State);
        fake.Installed.Add("Git.Git");
        var d = await a.DetectAsync(App("Git.Git"), default);
        Assert.Equal(DetectionState.Installed, d.State);
        Assert.Contains("1.2.3", d.Detail);
    }

    [Fact]
    public void Already_installed_and_reboot_codes_count_as_success()
    {
        Assert.Equal(InstallOutcome.AlreadyInstalled, WinGetCodes.Classify(WinGetCodes.PackageAlreadyInstalled).Outcome);
        Assert.Equal(InstallOutcome.SucceededRebootRequired, WinGetCodes.Classify(3010).Outcome);
        Assert.True(WinGetCodes.Classify(WinGetCodes.InstallNoNetwork).Transient);
        Assert.False(WinGetCodes.Classify(1223).Transient); // UAC denied: ask the user, never auto-retry
    }
}

public class CatalogTests
{
    [Fact]
    public void Embedded_catalog_matches_web_catalog_and_is_sane()
    {
        var c = CatalogResolver.LoadEmbedded();
        Assert.True(c.Apps.Count >= 50);
        var supported = c.Apps.Where(a => a.SupportedByAgent).Select(a => a.AppId).Order().ToArray();
        Assert.Equal(["7zip", "everything", "git", "notepadplusplus", "powertoys", "sharex", "vlc", "vscode"], supported);
        Assert.All(c.Apps.Where(a => a.SupportedByAgent), a =>
        {
            Assert.Equal("winget", a.InstallMethod);
            Assert.Matches(CatalogResolver.PackageIdRx(), a.PackageId!);
        });
        var webCatalog = File.ReadAllText(Path.Combine(Paths.RepoRoot, "apps", "web", "data", "software-catalog.json"));
        using var doc = System.Text.Json.JsonDocument.Parse(webCatalog);
        Assert.Equal(doc.RootElement.GetProperty("apps").GetArrayLength(), c.Apps.Count);
    }

    [Fact]
    public void Catalog_entry_with_unsafe_package_id_is_never_installable()
    {
        using var doc = System.Text.Json.JsonDocument.Parse("""
            {"catalogVersion":"t","apps":[{"appId":"evil","name":"Evil","resourceType":"desktop_app","install":{"supportedByAgent":true,"method":"winget","packageId":"x & calc"},"links":{"officialWebsite":"https://e"}}]}
            """);
        var c = CatalogResolver.FromJson(doc.RootElement);
        Assert.False(c.Resolve("evil")!.SupportedByAgent);
        Assert.Null(c.Resolve("evil")!.PackageId);
    }
}

public class RedactionTests
{
    [Theory]
    [InlineData("password=hunter2 ok", "hunter2")]
    [InlineData("token: abc.def.ghi", "abc.def.ghi")]
    [InlineData("Authorization: Bearer eyJhbGciOiJIUzI1NiJ9.x", "eyJhbGciOiJIUzI1NiJ9")]
    [InlineData(@"C:\Users\phuc\AppData\Local\Temp\x.exe", "phuc")]
    [InlineData("/home/phuc/file", "phuc")]
    public void Secrets_and_user_paths_are_removed(string input, string secret)
    {
        Assert.DoesNotContain(secret, Redactor.Redact(input));
    }

    [Fact]
    public void Logger_output_is_redacted()
    {
        var log = new MemoryRunLogger();
        log.Info("cookie=SESSIONID123");
        Assert.DoesNotContain("SESSIONID123", log.Lines[0]);
    }
}
