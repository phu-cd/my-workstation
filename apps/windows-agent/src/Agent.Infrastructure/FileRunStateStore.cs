using System.Text.Json;
using MyWorkstation.Agent.Core.Tasks;

namespace MyWorkstation.Agent.Infrastructure;

/// <summary>Persists each run to &lt;root&gt;/runs/&lt;runId&gt;/state.json with an atomic replace, so a crash never leaves a half-written file.</summary>
public sealed class FileRunStateStore(string root) : IRunStateStore
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private string RunsDir => Path.Combine(root, "runs");

    public string RunDirectory(string runId) => Path.Combine(RunsDir, runId);

    public void Save(RunRecord run)
    {
        var dir = RunDirectory(run.RunId);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "state.json");
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(run, Json));
        File.Move(tmp, path, overwrite: true);
    }

    public RunRecord? Load(string runId)
    {
        var path = Path.Combine(RunDirectory(runId), "state.json");
        if (!File.Exists(path)) return null;
        try { return JsonSerializer.Deserialize<RunRecord>(File.ReadAllText(path), Json); }
        catch (JsonException) { return null; }
    }

    public RunRecord? FindUnfinished()
    {
        if (!Directory.Exists(RunsDir)) return null;
        return Directory.EnumerateDirectories(RunsDir)
            .Select(d => Load(Path.GetFileName(d)))
            .Where(r => r is not null && r.State != RunState.Finished && r.Tasks.Any(t => !t.IsTerminal))
            .OrderByDescending(r => r!.CreatedAt)
            .FirstOrDefault();
    }
}
