namespace MyWorkstation.Agent.Core.Tasks;

public interface IRunStateStore
{
    void Save(RunRecord run);
    RunRecord? Load(string runId);
    /// <summary>Most recent run that did not finish (Agent closed / crashed mid-way).</summary>
    RunRecord? FindUnfinished();
    string RunDirectory(string runId);
}

public sealed class InMemoryRunStateStore : IRunStateStore
{
    private readonly Dictionary<string, string> _runs = new();
    public int SaveCount { get; private set; }
    public void Save(RunRecord run) { _runs[run.RunId] = System.Text.Json.JsonSerializer.Serialize(run); SaveCount++; }
    public RunRecord? Load(string runId) => _runs.TryGetValue(runId, out var j) ? System.Text.Json.JsonSerializer.Deserialize<RunRecord>(j) : null;
    public RunRecord? FindUnfinished() => _runs.Values.Select(j => System.Text.Json.JsonSerializer.Deserialize<RunRecord>(j)!)
        .Where(r => r.State is RunState.Running or RunState.Interrupted or RunState.Planned && r.Tasks.Any(t => !t.IsTerminal))
        .OrderByDescending(r => r.CreatedAt).FirstOrDefault();
    public string RunDirectory(string runId) => Path.Combine(Path.GetTempPath(), "mw-test-runs", runId);
}
