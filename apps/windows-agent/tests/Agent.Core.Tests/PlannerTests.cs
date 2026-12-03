using MyWorkstation.Agent.Core.Planning;

namespace MyWorkstation.Agent.Tests;

public class PlannerTests
{
    [Fact]
    public async Task Plans_supported_apps_and_skips_others_with_reasons()
    {
        var h = new TestHost();
        var plan = await h.Planner.CreatePlanAsync(TestHost.Profile("7zip", "vscode", "photoshop", "photopea", "ext-dark-reader"), Sys.GoodWindows(), default);
        Assert.False(plan.IsBlocked);
        Assert.Equal(["vscode", "7zip"], plan.ToInstall.Select(e => e.AppId)); // non-admin first
        Assert.Equal(PlanAction.SkipNotSupported, plan.Entries.Single(e => e.AppId == "photoshop").Action); // paid app, manual install
        Assert.Equal(PlanAction.SkipNotRequested, plan.Entries.Single(e => e.AppId == "photopea").Action);  // web service, bookmark only
        Assert.All(plan.Entries, e => Assert.False(string.IsNullOrWhiteSpace(e.Reason)));
    }

    [Fact]
    public async Task Already_installed_apps_are_skipped_M1_I03()
    {
        var h = new TestHost();
        h.WinGet.Installed.Add("7zip.7zip");
        var plan = await h.Planner.CreatePlanAsync(TestHost.Profile("7zip", "vlc", "notepadplusplus"), Sys.GoodWindows(), default);
        Assert.Equal(PlanAction.SkipAlreadyInstalled, plan.Entries.Single(e => e.AppId == "7zip").Action);
        Assert.Equal(2, plan.ToInstall.Count());
    }

    [Fact]
    public async Task Unknown_app_id_is_skipped_not_fatal()
    {
        var h = new TestHost();
        var p = MyWorkstation.Agent.Core.Profiles.ProfileLoader.LoadFile(Path.Combine(Paths.Examples, "valid", "unknown-app-id.json")).Profile!;
        var plan = await h.Planner.CreatePlanAsync(p, Sys.GoodWindows(), default);
        Assert.Equal(PlanAction.SkipUnknownApp, plan.Entries.Single(e => e.AppId == "does-not-exist").Action);
        Assert.Single(plan.ToInstall);
    }

    [Fact]
    public async Task Resource_type_mismatch_is_incompatible()
    {
        var h = new TestHost();
        var json = TestHost.ProfileJson("7zip").Replace("\"desktop_app\"", "\"system_utility\"");
        var p = MyWorkstation.Agent.Core.Profiles.ProfileLoader.LoadText(json).Profile!;
        var plan = await h.Planner.CreatePlanAsync(p, Sys.GoodWindows(), default);
        Assert.Equal(PlanAction.SkipIncompatible, plan.Entries[0].Action);
    }

    [Theory]
    [InlineData("winget.missing")]
    [InlineData("os.not_windows")]
    [InlineData("disk.low")]
    [InlineData("arch.mismatch")]
    [InlineData("os.too_old")]
    public async Task Blockers(string code)
    {
        var sys = code switch
        {
            "winget.missing" => Sys.GoodWindows(winget: false),
            "os.not_windows" => Sys.GoodWindows() with { IsWindows = false },
            "disk.low" => Sys.GoodWindows(freeGb: 1),
            "arch.mismatch" => Sys.GoodWindows(arch: "arm64"),
            _ => Sys.GoodWindows() with { OsBuild = 10240 },
        };
        var plan = await new TestHost().Planner.CreatePlanAsync(TestHost.Profile("7zip"), sys, default);
        Assert.True(plan.IsBlocked);
        Assert.Contains(plan.Checks, c => c.Code == code && c.Severity == Severity.Blocker);
    }

    [Fact]
    public async Task Offline_and_low_disk_are_warnings()
    {
        var plan = await new TestHost().Planner.CreatePlanAsync(TestHost.Profile("7zip"), Sys.GoodWindows(network: false, freeGb: 5), default);
        Assert.False(plan.IsBlocked);
        Assert.Contains(plan.Checks, c => c.Code == "network.offline" && c.Severity == Severity.Warning);
        Assert.Contains(plan.Checks, c => c.Code == "disk.warn");
    }

    [Fact]
    public async Task Admin_requirement_is_shown_before_start()
    {
        var plan = await new TestHost().Planner.CreatePlanAsync(TestHost.Profile("7zip", "vscode"), Sys.GoodWindows(), default);
        Assert.True(plan.AnyRequiresAdmin);
        Assert.True(plan.ToInstall.Single(e => e.AppId == "7zip").RequiresAdmin);
        Assert.False(plan.ToInstall.Single(e => e.AppId == "vscode").RequiresAdmin);
    }

    [Fact]
    public async Task Planning_runs_no_install_commands()
    {
        var h = new TestHost();
        await h.Planner.CreatePlanAsync(TestHost.Profile("7zip", "vlc", "git"), Sys.GoodWindows(), default);
        Assert.DoesNotContain(h.WinGet.Calls, c => c.Args[0] == "install");
    }
}
