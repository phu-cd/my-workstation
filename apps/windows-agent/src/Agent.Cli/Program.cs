using MyWorkstation.Agent.Core.Engine;
using MyWorkstation.Agent.Core.Planning;
using MyWorkstation.Agent.Core.Profiles;
using MyWorkstation.Agent.Core.Reporting;
using MyWorkstation.Agent.Infrastructure;

// mw-agent: headless companion to the WinForms Agent, used for CI and troubleshooting.
//   mw-agent validate <profile.json>
//   mw-agent plan     <profile.json>
//   mw-agent run      <profile.json> --yes [--accept-package-agreements]   (Windows only)
//   mw-agent prereqs  [--check] [--quiet] [--no-fallback]                  (Windows only; prepares WinGet)
//   mw-agent resume   --yes                                                 (Windows only)
Console.OutputEncoding = System.Text.Encoding.UTF8;
if (args.Length == 0 || args[0] is "-h" or "--help") { Usage(); return 2; }
var cmd = args[0];
var yes = args.Contains("--yes");
var accept = args.Contains("--accept-package-agreements");
var path = args.Skip(1).FirstOrDefault(a => !a.StartsWith("--"));

if (cmd == "prereqs")
{
    // mw-agent prereqs [--check] [--quiet] [--no-fallback]  → same engine as MyWorkstation.Agent.exe --check / --install-prereqs
    var flags = args.Skip(1).Where(a => a != "--check").Prepend(args.Contains("--check") ? "--check" : "--install-prereqs");
    return await PrereqCli.RunAsync(MyWorkstation.Agent.Core.Prerequisites.AgentArgs.Parse(flags), Console.Out, CancellationToken.None);
}
if (cmd == "resume") return await Resume();
if (path is null) { Usage(); return 2; }

var load = ProfileLoader.LoadFile(path);
if (!load.Ok)
{
    Console.Error.WriteLine($"Profile KHÔNG hợp lệ ({load.Errors.Count} lỗi):");
    foreach (var e in load.Errors) Console.Error.WriteLine($"  - {e}");
    return 3;
}
var profile = load.Profile!;
Console.WriteLine($"Profile hợp lệ: \"{profile.Name}\" ({profile.ProfileId}), schema {profile.SchemaVersion}, {profile.Items.Count} mục.");
if (cmd == "validate") return 0;

var host = new AgentHost();
var sys = await host.Inspector.InspectAsync(CancellationToken.None);
Console.WriteLine($"Hệ thống: {sys.OsDescription} build {sys.OsBuild} {sys.Architecture}; admin={sys.IsElevated}; trống {sys.FreeDiskBytes / 1024 / 1024 / 1024} GB; winget={sys.WinGetVersion ?? "không có"}; mạng={sys.NetworkAvailable}");
var plan = await host.Planner.CreatePlanAsync(profile, sys, CancellationToken.None);
PrintPlan(plan);
if (cmd == "plan") return plan.IsBlocked ? 4 : 0;

if (cmd != "run") { Usage(); return 2; }
if (plan.IsBlocked) { Console.Error.WriteLine("Không thể cài: có điều kiện chặn (xem trên)."); return 4; }
if (!yes) { Console.Error.WriteLine("Cần --yes để xác nhận cài đặt (tương đương bước xác nhận trên giao diện)."); return 5; }
var run = host.Tasks.CreateRun(plan, Path.GetFullPath(path), load.ContentHash!, accept);
return await Execute(host, run);

async Task<int> Resume()
{
    var host = new AgentHost();
    var run = host.Tasks.PrepareResume();
    if (run is null) { Console.WriteLine("Không có lần cài nào bị dở dang."); return 0; }
    Console.WriteLine($"Tiếp tục run {run.RunId} ({run.ProfileName}).");
    if (!yes) { Console.Error.WriteLine("Cần --yes để tiếp tục."); return 5; }
    return await Execute(host, run);
}

static async Task<int> Execute(AgentHost host, MyWorkstation.Agent.Core.Tasks.RunRecord run)
{
    var log = host.LoggerFor(run);
    log.Line += Console.WriteLine;
    var engine = host.EngineFor(log);
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; Console.WriteLine("Sẽ dừng sau ứng dụng hiện tại…"); engine.RequestStop(); };
    await engine.RunAsync(run, null, CancellationToken.None);
    var report = host.WriteReport(run);
    Console.WriteLine();
    Console.WriteLine(RunReport.ToText(run));
    Console.WriteLine($"Báo cáo: {report}\nLog: {log.Path}");
    return run.Tasks.Any(t => t.Status == MyWorkstation.Agent.Core.Tasks.TaskState.Failed) ? 1 : 0;
}

static void PrintPlan(InstallationPlan plan)
{
    foreach (var c in plan.Checks) Console.WriteLine($"[{c.Severity}] {c.Message}");
    Console.WriteLine("Kế hoạch:");
    foreach (var e in plan.Entries) Console.WriteLine($"  {e.Action,-22} {e.DisplayName,-28} {e.Reason}");
}

static void Usage() => Console.Error.WriteLine("""
    mw-agent validate <profile.json>
    mw-agent plan <profile.json>
    mw-agent run <profile.json> --yes [--accept-package-agreements]
    mw-agent resume --yes
    mw-agent prereqs [--check] [--quiet] [--no-fallback]
    """);
