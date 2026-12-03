using MyWorkstation.Agent.Core.Abstractions;
using MyWorkstation.Agent.Core.Planning;

namespace MyWorkstation.Agent.Core.Tasks;

/// <summary>Owns the RunRecord: legal state transitions, persistence after every change, resume and retry rules.</summary>
public sealed class TaskManager(IRunStateStore store, IClock clock)
{
    public const int MaxRetries = 2; // at most 1 + 2 attempts per task, across automatic and user retries

    private static readonly Dictionary<TaskState, TaskState[]> Allowed = new()
    {
        [TaskState.Pending] = [TaskState.Checking, TaskState.Cancelled, TaskState.Skipped],
        [TaskState.Checking] = [TaskState.Ready, TaskState.Skipped, TaskState.Failed, TaskState.Cancelled, TaskState.Pending],
        [TaskState.Ready] = [TaskState.Running, TaskState.Cancelled],
        [TaskState.Running] = [TaskState.Completed, TaskState.Failed, TaskState.Cancelled, TaskState.Pending],
        [TaskState.Failed] = [TaskState.Pending],
        [TaskState.Cancelled] = [TaskState.Pending],
        [TaskState.Completed] = [],
        [TaskState.Skipped] = [],
    };

    public RunRecord CreateRun(InstallationPlan plan, string profilePath, string profileHash, bool agreementsAccepted)
    {
        var runId = $"{clock.UtcNow:yyyyMMdd-HHmmss}-{plan.Profile.ProfileId}";
        var run = new RunRecord
        {
            RunId = runId, ProfileId = plan.Profile.ProfileId, ProfileName = plan.Profile.Name, ProfileHash = profileHash,
            ProfilePath = profilePath, CreatedAt = clock.UtcNow, PackageAgreementsAccepted = agreementsAccepted,
        };
        var n = 0;
        foreach (var e in plan.Entries)
        {
            if (e.WillInstall)
                run.Tasks.Add(new InstallTask { TaskId = $"t{++n:00}-{e.AppId}", AppId = e.AppId, DisplayName = e.DisplayName, LogPath = Path.Combine(store.RunDirectory(runId), "agent.log") });
            else
                run.Skipped.Add(new SkippedEntry(e.AppId, e.DisplayName, e.Action.ToString(), e.Reason));
        }
        store.Save(run);
        return run;
    }

    public void Transition(RunRecord run, InstallTask task, TaskState to)
    {
        if (!Allowed[task.Status].Contains(to)) throw new InvalidOperationException($"Illegal transition {task.Status} → {to} for {task.TaskId}");
        task.Status = to;
        if (to == TaskState.Running) task.StartedAt = clock.UtcNow;
        if (task.IsTerminal) task.CompletedAt = clock.UtcNow;
        store.Save(run);
    }

    public void Persist(RunRecord run) => store.Save(run);

    public bool CanRetry(InstallTask t) => t.Status == TaskState.Failed && t.Retryable && t.RetryCount < MaxRetries;

    /// <summary>User-initiated retry of failed tasks that are classified as retryable and under the retry limit.</summary>
    public IReadOnlyList<InstallTask> PrepareRetry(RunRecord run)
    {
        var retry = run.Tasks.Where(CanRetry).ToList();
        foreach (var t in retry)
        {
            t.RetryCount++;
            t.ErrorCode = null; t.ErrorMessage = null; t.ExitCode = null; t.CompletedAt = null;
            Transition(run, t, TaskState.Pending);
        }
        run.State = RunState.Planned;
        store.Save(run);
        return retry;
    }

    /// <summary>
    /// Resume after the Agent was closed/crashed: tasks caught mid-flight go back to Pending and will be
    /// re-checked (detection runs again before installing, so a finished install is not repeated).
    /// Cancelled tasks are resumed too; Completed/Skipped/Failed stay as they are.
    /// </summary>
    public RunRecord? PrepareResume()
    {
        var run = store.FindUnfinished();
        if (run is null) return null;
        foreach (var t in run.Tasks.Where(t => t.Status is TaskState.Running or TaskState.Checking or TaskState.Ready or TaskState.Cancelled))
        {
            t.Note = t.Status == TaskState.Running ? "Agent đã bị đóng khi đang cài; sẽ kiểm tra lại trước khi cài." : t.Note;
            t.Status = TaskState.Pending;
            t.StartedAt = null;
        }
        run.State = RunState.Interrupted;
        store.Save(run);
        return run;
    }
}
