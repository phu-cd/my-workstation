using System.Text.Json;
using MyWorkstation.Agent.Core.Prerequisites;

namespace MyWorkstation.Agent.Infrastructure;

/// <summary>Runs the prerequisite phase with a log file and a result file next to the other Agent data. Shared by the GUI and the CLI modes.</summary>
public sealed class PrereqService
{
    public string SetupDir { get; }
    public string LogPath { get; }
    public string ResultPath => Path.Combine(SetupDir, "last-prereq-result.json");
    public FileRunLogger Log { get; }
    public static string AgentVersion => typeof(PrereqService).Assembly.GetName().Version?.ToString(3) ?? "0";

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public PrereqService(string? dataRoot = null, IPrereqEnvironment? env = null)
    {
        SetupDir = Path.Combine(dataRoot ?? AgentHost.DefaultDataRoot(), "setup");
        Directory.CreateDirectory(SetupDir);
        PruneOldLogs();
        LogPath = Path.Combine(SetupDir, $"prereq-{DateTime.Now:yyyyMMdd-HHmmss}.log");
        Log = new FileRunLogger(LogPath);
        Environment = env ?? new PrereqEnvironment(Log);
        Runner = new PrereqRunner(Environment, Log);
    }

    public IPrereqEnvironment Environment { get; }
    public PrereqRunner Runner { get; }

    public async Task<PrereqResult> RunAsync(PrereqOptions options, IProgress<PrereqProgress>? progress, CancellationToken ct)
    {
        Log.Info($"My Workstation Agent {AgentVersion} — prerequisite phase ({(options.CheckOnly ? "check" : "install")}, fallback={options.AllowFallback})");
        var result = await Runner.RunAsync(options, progress, ct);
        Log.Info($"Kết quả: {result.Status} — {result.Message}");
        WriteResult(result);
        return result;
    }

    private void WriteResult(PrereqResult r)
    {
        try
        {
            var obj = new { r.Status, r.ExitCode, r.Message, r.WinGetVersion, r.WinGetPath, r.FailureCode, r.NeedsElevation, r.Retryable, r.Issues, AgentVersion, LogPath, At = DateTimeOffset.Now };
            File.WriteAllText(ResultPath, JsonSerializer.Serialize(obj, Json));
        }
        catch (Exception ex) { Log.Warn("Không ghi được kết quả: " + ex.Message); }
    }

    private void PruneOldLogs()
    {
        try { foreach (var f in new DirectoryInfo(SetupDir).GetFiles("prereq-*.log").OrderByDescending(f => f.LastWriteTimeUtc).Skip(20)) f.Delete(); } catch { }
    }
}
