using System.Text.Json.Serialization;

namespace MyWorkstation.Agent.Core.Tasks;

[JsonConverter(typeof(JsonStringEnumConverter<TaskState>))]
public enum TaskState { Pending, Checking, Ready, Running, Completed, Failed, Skipped, Cancelled }

/// <summary>Per-task record persisted to state.json (spec §7.4).</summary>
public sealed class InstallTask
{
    public required string TaskId { get; init; }
    public required string AppId { get; init; }
    public required string DisplayName { get; init; }
    public TaskState Status { get; set; } = TaskState.Pending;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public int? ExitCode { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; }
    public bool Retryable { get; set; }
    public bool RebootRequired { get; set; }
    public string? Note { get; set; }
    public string? LogPath { get; set; }

    [JsonIgnore] public bool IsTerminal => Status is TaskState.Completed or TaskState.Failed or TaskState.Skipped or TaskState.Cancelled;
}

[JsonConverter(typeof(JsonStringEnumConverter<RunState>))]
public enum RunState { Planned, Running, Finished, Interrupted }

public sealed class RunRecord
{
    public required string RunId { get; init; }
    public required string ProfileId { get; init; }
    public required string ProfileName { get; init; }
    public required string ProfileHash { get; init; }
    public required string ProfilePath { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public RunState State { get; set; } = RunState.Planned;
    public bool PackageAgreementsAccepted { get; set; }
    public List<InstallTask> Tasks { get; init; } = [];
    /// <summary>Plan entries that were not turned into tasks (already installed, unsupported…), kept for the report.</summary>
    public List<SkippedEntry> Skipped { get; init; } = [];
}

public sealed record SkippedEntry(string AppId, string DisplayName, string Action, string Reason);
