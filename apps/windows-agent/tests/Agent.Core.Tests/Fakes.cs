using MyWorkstation.Agent.Core.Abstractions;

namespace MyWorkstation.Agent.Tests;

/// <summary>Simulates winget.exe: tracks installed packages and returns scripted exit codes.</summary>
public sealed class FakeWinGet : IProcessRunner
{
    public HashSet<string> Installed { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>packageId → queue of exit codes for successive install attempts (default 0).</summary>
    public Dictionary<string, Queue<int>> InstallExitCodes { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> TimeoutOn { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<(string File, IReadOnlyList<string> Args)> Calls { get; } = [];
    public bool Available { get; set; } = true;
    public Action<string>? OnInstallStart { get; set; }

    public Task<ProcessResult> RunAsync(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken ct)
    {
        Calls.Add((fileName, arguments.ToList()));
        if (!Available) return Task.FromResult(new ProcessResult(-1, "", "not found", false));
        if (arguments[0] == "--version") return Task.FromResult(new ProcessResult(0, "v1.12.350\n", "", false));
        var id = arguments[Array.IndexOf(arguments.ToArray(), "--id") + 1];
        switch (arguments[0])
        {
            case "list":
                return Task.FromResult(Installed.Contains(id)
                    ? new ProcessResult(0, $"Name  Id  Version\n-----------\nApp   {id}  1.2.3\n", "", false)
                    : new ProcessResult(unchecked((int)0x8A150014), "No installed package found matching input criteria.", "", false));
            case "install":
                OnInstallStart?.Invoke(id);
                ct.ThrowIfCancellationRequested();
                if (TimeoutOn.Contains(id)) return Task.FromResult(new ProcessResult(-1, "", "", TimedOut: true));
                var code = InstallExitCodes.TryGetValue(id, out var q) && q.Count > 0 ? q.Dequeue() : 0;
                if (code == 0) Installed.Add(id);
                return Task.FromResult(new ProcessResult(code, code == 0 ? "Successfully installed" : "Installer failed", "", false));
            default:
                return Task.FromResult(new ProcessResult(2, "", "unexpected", false));
        }
    }
}

public sealed class FakeInspector(SystemInfo info) : ISystemInspector
{
    public Task<SystemInfo> InspectAsync(CancellationToken ct) => Task.FromResult(info);
}

public sealed class FixedClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 3, 4, 0, 0, TimeSpan.Zero);
}

public static class Sys
{
    public static SystemInfo GoodWindows(bool winget = true, bool network = true, long freeGb = 100, string arch = "x64", bool elevated = false) =>
        new(true, "Microsoft Windows 10.0.26100", 26100, arch, elevated, freeGb * 1024L * 1024 * 1024, winget, winget ? "v1.12.350" : null, network);
}

public static class Paths
{
    public static string RepoRoot
    {
        get
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d is not null && !File.Exists(Path.Combine(d.FullName, "pnpm-workspace.yaml"))) d = d.Parent;
            return d?.FullName ?? throw new InvalidOperationException("repo root not found");
        }
    }
    public static string Examples => Path.Combine(RepoRoot, "packages", "profile-schema", "examples");
}
