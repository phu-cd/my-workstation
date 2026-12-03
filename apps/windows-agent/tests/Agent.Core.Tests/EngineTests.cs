using MyWorkstation.Agent.Core.Engine;
using MyWorkstation.Agent.Core.Reporting;
using MyWorkstation.Agent.Core.Tasks;
using MyWorkstation.Agent.Infrastructure;
using MyWorkstation.Agent.Installers;

namespace MyWorkstation.Agent.Tests;

public class EngineTests
{
    [Fact]
    public async Task Three_app_scenario_installs_everything_M1_I02_simulated()
    {
        var h = new TestHost();
        var (_, run) = await h.PlanAndCreateRun(Sys.GoodWindows(), "7zip", "vlc", "notepadplusplus");
        var updates = new List<TaskUpdate>();
        await h.Engine().RunAsync(run, new SyncProgress<TaskUpdate>(updates.Add), default);
        Assert.All(run.Tasks, t => Assert.Equal(TaskState.Completed, t.Status));
        Assert.Equal(RunState.Finished, run.State);
        Assert.Contains("7zip.7zip", h.WinGet.Installed);
        Assert.Equal(3, h.WinGet.Calls.Count(c => c.Args[0] == "install"));
        Assert.Contains(updates, u => u.Status == TaskState.Running);
        Assert.Equal(3, updates.Last().Done);
        Assert.All(run.Tasks, t => { Assert.NotNull(t.StartedAt); Assert.NotNull(t.CompletedAt); Assert.Equal(0, t.ExitCode); });
    }

    [Fact]
    public async Task App_installed_between_plan_and_run_is_skipped()
    {
        var h = new TestHost();
        var (_, run) = await h.PlanAndCreateRun(Sys.GoodWindows(), "7zip", "vlc");
        h.WinGet.Installed.Add("VideoLAN.VLC");
        await h.Engine().RunAsync(run, null, default);
        Assert.Equal(TaskState.Skipped, run.Tasks.Single(t => t.AppId == "vlc").Status);
        Assert.DoesNotContain(h.WinGet.Calls, c => c.Args[0] == "install" && c.Args.Contains("VideoLAN.VLC"));
    }

    [Fact]
    public async Task Installer_failure_is_reported_and_others_continue_M1_I04()
    {
        var h = new TestHost();
        h.WinGet.InstallExitCodes["VideoLAN.VLC"] = new([unchecked((int)0x8A150011)]); // hash mismatch: not retryable
        var (_, run) = await h.PlanAndCreateRun(Sys.GoodWindows(), "7zip", "vlc", "notepadplusplus");
        await h.Engine().RunAsync(run, null, default);
        var vlc = run.Tasks.Single(t => t.AppId == "vlc");
        Assert.Equal(TaskState.Failed, vlc.Status);
        Assert.Equal("hash_mismatch", vlc.ErrorCode);
        Assert.False(vlc.Retryable);
        Assert.Equal(2, run.Tasks.Count(t => t.Status == TaskState.Completed));
        Assert.Contains("Thất bại", RunReport.ToText(run));
    }

    [Fact]
    public async Task Network_error_is_auto_retried_once_then_succeeds()
    {
        var h = new TestHost();
        h.WinGet.InstallExitCodes["7zip.7zip"] = new([WinGetCodes.InstallNoNetwork, 0]);
        var (_, run) = await h.PlanAndCreateRun(Sys.GoodWindows(), "7zip");
        await h.Engine().RunAsync(run, null, default);
        var t = run.Tasks.Single();
        Assert.Equal(TaskState.Completed, t.Status);
        Assert.Equal(1, t.RetryCount);
    }

    [Fact]
    public async Task Offline_failure_stays_failed_but_user_can_retry_with_a_limit()
    {
        var h = new TestHost();
        h.WinGet.InstallExitCodes["7zip.7zip"] = new([WinGetCodes.InstallNoNetwork, WinGetCodes.InstallNoNetwork, WinGetCodes.InstallNoNetwork, WinGetCodes.InstallNoNetwork]);
        var (_, run) = await h.PlanAndCreateRun(Sys.GoodWindows(network: false), "7zip");
        await h.Engine().RunAsync(run, null, default);
        var t = run.Tasks.Single();
        Assert.Equal(TaskState.Failed, t.Status);
        Assert.Equal("network", t.ErrorCode);
        Assert.True(h.Tasks.CanRetry(t)); // 1 retry used, limit 2

        Assert.Single(h.Tasks.PrepareRetry(run));
        await h.Engine().RunAsync(run, null, default);
        Assert.Equal(TaskState.Failed, t.Status);
        Assert.Equal(2, t.RetryCount);
        Assert.False(h.Tasks.CanRetry(t));          // bounded: no infinite retry
        Assert.Empty(h.Tasks.PrepareRetry(run));
        Assert.Equal(3, h.WinGet.Calls.Count(c => c.Args[0] == "install"));
    }

    [Fact]
    public async Task User_retry_succeeds_after_closing_the_app_in_use()
    {
        var h = new TestHost();
        h.WinGet.InstallExitCodes["Notepad++.Notepad++"] = new([WinGetCodes.InstallPackageInUse, 0]);
        var (_, run) = await h.PlanAndCreateRun(Sys.GoodWindows(), "notepadplusplus");
        await h.Engine().RunAsync(run, null, default);
        Assert.Equal(TaskState.Failed, run.Tasks[0].Status); // not transient → no auto retry
        h.Tasks.PrepareRetry(run);
        await h.Engine().RunAsync(run, null, default);
        Assert.Equal(TaskState.Completed, run.Tasks[0].Status);
    }

    [Theory]
    [InlineData(unchecked((int)0x8A15010F), "blocked_by_policy", false)]
    [InlineData(unchecked((int)0x8A150105), "disk_full", true)]
    [InlineData(1223, "cancelled_or_uac_denied", true)]
    [InlineData(unchecked((int)0x8A150041), "agreements_not_accepted", false)]
    [InlineData(unchecked((int)0x8A150014), "package_not_found", false)]
    [InlineData(12345, "installer_failed", false)]
    public async Task Failure_classification(int exit, string code, bool retryable)
    {
        var h = new TestHost();
        h.WinGet.InstallExitCodes["7zip.7zip"] = new([exit]);
        var (_, run) = await h.PlanAndCreateRun(Sys.GoodWindows(), "7zip");
        await h.Engine().RunAsync(run, null, default);
        var t = run.Tasks.Single();
        Assert.Equal(TaskState.Failed, t.Status);
        Assert.Equal(code, t.ErrorCode);
        Assert.Equal(retryable, t.Retryable);
        Assert.Equal(exit, t.ExitCode);
    }

    [Fact]
    public async Task Reboot_required_is_success_with_note_and_never_reboots()
    {
        var h = new TestHost();
        h.WinGet.InstallExitCodes["Git.Git"] = new([WinGetCodes.RebootRequiredToFinish]);
        var (_, run) = await h.PlanAndCreateRun(Sys.GoodWindows(), "git");
        await h.Engine().RunAsync(run, null, default);
        Assert.Equal(TaskState.Completed, run.Tasks[0].Status);
        Assert.True(run.Tasks[0].RebootRequired);
        Assert.Contains("khởi động lại", RunReport.ToText(run));
        Assert.DoesNotContain(h.WinGet.Calls, c => c.File != "winget");
    }

    [Fact]
    public async Task Timeout_fails_the_task_as_retryable()
    {
        var h = new TestHost();
        h.WinGet.TimeoutOn.Add("7zip.7zip");
        var (_, run) = await h.PlanAndCreateRun(Sys.GoodWindows(), "7zip");
        await h.Engine().RunAsync(run, null, default);
        Assert.Equal("timeout", run.Tasks[0].ErrorCode);
        Assert.True(run.Tasks[0].Retryable);
    }

    [Fact]
    public async Task Stop_request_cancels_remaining_tasks_after_current_one()
    {
        var h = new TestHost();
        var (_, run) = await h.PlanAndCreateRun(Sys.GoodWindows(), "7zip", "vlc", "notepadplusplus");
        var engine = h.Engine();
        h.WinGet.OnInstallStart = id => { if (id == "7zip.7zip") engine.RequestStop(); };
        await engine.RunAsync(run, null, default);
        var byApp = run.Tasks.ToDictionary(t => t.AppId);
        Assert.Equal(TaskState.Completed, byApp["7zip"].Status);   // current installer allowed to finish
        Assert.Equal(TaskState.Cancelled, byApp["vlc"].Status);
        Assert.Equal(TaskState.Cancelled, byApp["notepadplusplus"].Status);
        Assert.Equal(RunState.Finished, run.State);
    }

    [Fact]
    public async Task User_declines_confirmation_nothing_is_installed()
    {
        var h = new TestHost();
        var plan = await h.Planner.CreatePlanAsync(TestHost.Profile("7zip", "vlc"), Sys.GoodWindows(), default);
        // The UI only creates a run after the user confirms; declining means no run is created.
        Assert.Equal(2, plan.ToInstall.Count());
        Assert.DoesNotContain(h.WinGet.Calls, c => c.Args[0] == "install");
        Assert.Null(h.Store.FindUnfinished());
    }

    [Fact]
    public async Task Resume_after_agent_closed_mid_install()
    {
        var root = Path.Combine(Path.GetTempPath(), "mw-resume-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new FileRunStateStore(root);
            var h = new TestHost(store);
            var (_, run) = await h.PlanAndCreateRun(Sys.GoodWindows(), "7zip", "vlc", "notepadplusplus");
            // Simulate the process being killed: 7zip finished, vlc was mid-install (the installer itself completed), notepad++ not started.
            var t7 = run.Tasks.Single(t => t.AppId == "7zip");
            foreach (var st in new[] { TaskState.Checking, TaskState.Ready, TaskState.Running, TaskState.Completed }) h.Tasks.Transition(run, t7, st);
            var tv = run.Tasks.Single(t => t.AppId == "vlc");
            foreach (var st in new[] { TaskState.Checking, TaskState.Ready, TaskState.Running }) h.Tasks.Transition(run, tv, st);
            run.State = RunState.Running; h.Tasks.Persist(run);
            h.WinGet.Installed.Add("7zip.7zip");
            h.WinGet.Installed.Add("VideoLAN.VLC");

            var h2 = new TestHost(new FileRunStateStore(root));
            h2.WinGet.Installed.UnionWith(h.WinGet.Installed);
            var resumed = h2.Tasks.PrepareResume();
            Assert.NotNull(resumed);
            Assert.Equal(TaskState.Completed, resumed!.Tasks.Single(t => t.AppId == "7zip").Status);
            Assert.Equal(TaskState.Pending, resumed.Tasks.Single(t => t.AppId == "vlc").Status);
            await h2.Engine().RunAsync(resumed, null, default);
            Assert.Equal(TaskState.Skipped, resumed.Tasks.Single(t => t.AppId == "vlc").Status); // re-detected, not reinstalled
            Assert.Equal(TaskState.Completed, resumed.Tasks.Single(t => t.AppId == "notepadplusplus").Status);
            Assert.DoesNotContain(h2.WinGet.Calls, c => c.Args[0] == "install" && c.Args.Contains("7zip.7zip"));
            Assert.Null(new FileRunStateStore(root).FindUnfinished());
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public async Task State_is_persisted_after_every_transition()
    {
        var store = new MyWorkstation.Agent.Core.Tasks.InMemoryRunStateStore();
        var h = new TestHost(store);
        var (_, run) = await h.PlanAndCreateRun(Sys.GoodWindows(), "7zip");
        var before = store.SaveCount;
        await h.Engine().RunAsync(run, null, default);
        Assert.True(store.SaveCount - before >= 4); // checking, ready, running, completed (+ run state)
    }

    [Fact]
    public void Illegal_transitions_are_rejected()
    {
        var tm = new TaskManager(new MyWorkstation.Agent.Core.Tasks.InMemoryRunStateStore(), new FixedClock());
        var run = new RunRecord { RunId = "r", ProfileId = "p", ProfileName = "p", ProfileHash = "h", ProfilePath = "x", CreatedAt = DateTimeOffset.UtcNow };
        var t = new InstallTask { TaskId = "t", AppId = "a", DisplayName = "A" };
        run.Tasks.Add(t);
        Assert.Throws<InvalidOperationException>(() => tm.Transition(run, t, TaskState.Completed));
    }

}

/// <summary>Synchronous IProgress (System.Progress posts to the thread pool, which makes assertions racy).</summary>
public sealed class SyncProgress<T>(Action<T> a) : IProgress<T> { public void Report(T value) => a(value); }
