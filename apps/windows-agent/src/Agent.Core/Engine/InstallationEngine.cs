using MyWorkstation.Agent.Core.Abstractions;
using MyWorkstation.Agent.Core.Catalog;
using MyWorkstation.Agent.Core.Logging;
using MyWorkstation.Agent.Core.Tasks;

namespace MyWorkstation.Agent.Core.Engine;

/// <summary>Progress event. Status is a snapshot taken when the event was raised (Task is the live, mutable record).</summary>
public sealed record TaskUpdate(InstallTask Task, TaskState Status, int Done, int Total);

public sealed class EngineOptions
{
    public TimeSpan TaskTimeout { get; init; } = TimeSpan.FromMinutes(30);
    /// <summary>Automatic retries for transient errors (network, another install running). Counted in RetryCount.</summary>
    public int AutoRetries { get; init; } = 1;
    public TimeSpan AutoRetryDelay { get; init; } = TimeSpan.FromSeconds(15);
}

/// <summary>
/// Executes Pending tasks one at a time: re-detect (Checking) → Ready → Running → Completed/Failed.
/// Persists state after every transition so a crash can be resumed. Never installs anything that is not in the run.
/// </summary>
public sealed class InstallationEngine(CatalogResolver catalog, IAdapterRegistry adapters, TaskManager tasks, IRunLogger log, EngineOptions? options = null)
{
    private readonly EngineOptions _opt = options ?? new EngineOptions();
    private volatile bool _stopRequested;

    /// <summary>Graceful stop: the current installer is allowed to finish (killing an installer can corrupt the app); remaining tasks become Cancelled.</summary>
    public void RequestStop() => _stopRequested = true;

    public async Task RunAsync(RunRecord run, IProgress<TaskUpdate>? progress, CancellationToken ct)
    {
        _stopRequested = false;
        run.State = RunState.Running;
        tasks.Persist(run);
        log.Info($"Run {run.RunId} bắt đầu: {run.Tasks.Count(t => t.Status == TaskState.Pending)} tác vụ chờ.");
        var total = run.Tasks.Count;

        foreach (var task in run.Tasks.Where(t => t.Status == TaskState.Pending).ToList())
        {
            if (_stopRequested || ct.IsCancellationRequested)
            {
                tasks.Transition(run, task, TaskState.Cancelled);
                task.ErrorMessage = "Người dùng đã dừng trước khi tác vụ bắt đầu.";
                tasks.Persist(run);
                Report(progress, run, task, total);
                continue;
            }
            await RunOneAsync(run, task, progress, total, ct);
        }

        run.State = run.Tasks.All(t => t.IsTerminal) ? RunState.Finished : RunState.Interrupted;
        tasks.Persist(run);
        log.Info($"Run {run.RunId} kết thúc: {Summary(run)}");
    }

    private async Task RunOneAsync(RunRecord run, InstallTask task, IProgress<TaskUpdate>? progress, int total, CancellationToken ct)
    {
        var app = catalog.Resolve(task.AppId);
        var adapter = app is null ? null : adapters.For(app);
        tasks.Transition(run, task, TaskState.Checking);
        Report(progress, run, task, total);
        if (app is null || adapter is null)
        {
            Fail(run, task, null, "not_supported", "Ứng dụng không còn được Agent hỗ trợ.", retryable: false);
            Report(progress, run, task, total);
            return;
        }

        // Re-detect right before installing (covers resume and apps installed meanwhile).
        try
        {
            var det = await adapter.DetectAsync(app, ct);
            if (det.State == DetectionState.Installed)
            {
                task.Note = "Đã có trên máy — bỏ qua.";
                tasks.Transition(run, task, TaskState.Skipped);
                log.Info($"{app.AppId}: đã cài, bỏ qua.");
                Report(progress, run, task, total);
                return;
            }
        }
        catch (OperationCanceledException) { tasks.Transition(run, task, TaskState.Cancelled); Report(progress, run, task, total); return; }

        tasks.Transition(run, task, TaskState.Ready);
        while (true)
        {
            tasks.Transition(run, task, TaskState.Running);
            Report(progress, run, task, total);
            log.Info($"{app.AppId}: cài đặt (lần {task.RetryCount + 1}) qua {adapter.Method} {app.PackageId}");
            InstallResult result;
            try
            {
                result = await adapter.InstallAsync(app, new InstallContext(run.PackageAgreementsAccepted, _opt.TaskTimeout, m => log.Info($"{app.AppId}: {m}")), ct);
            }
            catch (OperationCanceledException)
            {
                task.ErrorMessage = "Đã hủy.";
                tasks.Transition(run, task, TaskState.Cancelled);
                Report(progress, run, task, total);
                return;
            }
            catch (Exception ex)
            {
                result = new InstallResult(InstallOutcome.Failed, null, "adapter_exception", ex.Message, Retryable: false);
            }

            task.ExitCode = result.ExitCode;
            if (result.IsSuccess)
            {
                task.RebootRequired = result.Outcome == InstallOutcome.SucceededRebootRequired;
                task.Note = result.Outcome switch
                {
                    InstallOutcome.AlreadyInstalled => "Đã có sẵn (installer báo đã cài).",
                    InstallOutcome.SucceededRebootRequired => "Cài xong — cần khởi động lại máy để hoàn tất (Agent không tự khởi động lại).",
                    _ => "Cài đặt thành công.",
                };
                task.ErrorCode = null; task.ErrorMessage = null;
                tasks.Transition(run, task, TaskState.Completed);
                log.Info($"{app.AppId}: {task.Note} (exit {result.ExitCode})");
                Report(progress, run, task, total);
                return;
            }
            if (result.Outcome == InstallOutcome.Cancelled)
            {
                task.ErrorCode = result.ErrorCode; task.ErrorMessage = result.Message;
                tasks.Transition(run, task, TaskState.Cancelled);
                Report(progress, run, task, total);
                return;
            }

            var autoRetriesUsed = task.RetryCount; // RetryCount includes earlier auto/user retries
            if (result.Transient && autoRetriesUsed < _opt.AutoRetries && task.RetryCount < TaskManager.MaxRetries && !_stopRequested)
            {
                task.RetryCount++;
                log.Warn($"{app.AppId}: lỗi tạm thời ({result.ErrorCode}): {result.Message}. Tự thử lại sau {_opt.AutoRetryDelay.TotalSeconds:0}s.");
                tasks.Transition(run, task, TaskState.Failed);
                task.ErrorCode = result.ErrorCode; task.ErrorMessage = result.Message; task.Retryable = true;
                tasks.Transition(run, task, TaskState.Pending);
                tasks.Transition(run, task, TaskState.Checking);
                tasks.Transition(run, task, TaskState.Ready);
                try { await Task.Delay(_opt.AutoRetryDelay, ct); } catch (OperationCanceledException) { tasks.Transition(run, task, TaskState.Cancelled); Report(progress, run, task, total); return; }
                continue;
            }
            Fail(run, task, result.ExitCode, result.ErrorCode, result.Message, result.Retryable);
            Report(progress, run, task, total);
            return;
        }
    }

    private void Fail(RunRecord run, InstallTask task, int? exit, string? code, string? message, bool retryable)
    {
        task.ExitCode = exit; task.ErrorCode = code; task.ErrorMessage = message; task.Retryable = retryable;
        tasks.Transition(run, task, TaskState.Failed);
        log.Error($"{task.AppId}: thất bại ({code}, exit {exit?.ToString() ?? "-"}): {message}{(retryable ? " [có thể thử lại]" : "")}");
    }

    private static void Report(IProgress<TaskUpdate>? p, RunRecord run, InstallTask t, int total) =>
        p?.Report(new TaskUpdate(t, t.Status, run.Tasks.Count(x => x.IsTerminal), total));

    public static string Summary(RunRecord run) =>
        $"{run.Tasks.Count(t => t.Status == TaskState.Completed)} thành công, {run.Tasks.Count(t => t.Status == TaskState.Failed)} thất bại, " +
        $"{run.Tasks.Count(t => t.Status == TaskState.Skipped) + run.Skipped.Count} bỏ qua, {run.Tasks.Count(t => t.Status == TaskState.Cancelled)} đã hủy";
}
