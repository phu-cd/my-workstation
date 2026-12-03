using System.Text;
using MyWorkstation.Agent.Core.Engine;
using MyWorkstation.Agent.Core.Tasks;

namespace MyWorkstation.Agent.Core.Reporting;

public static class RunReport
{
    public static string ToText(RunRecord run)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"My Workstation Agent — báo cáo cài đặt");
        sb.AppendLine($"Profile : {run.ProfileName} ({run.ProfileId})");
        sb.AppendLine($"Run     : {run.RunId}  ({run.State})");
        sb.AppendLine($"Tổng kết: {InstallationEngine.Summary(run)}");
        if (run.Tasks.Any(t => t.RebootRequired)) sb.AppendLine("Lưu ý   : Cần khởi động lại máy để hoàn tất một số ứng dụng. Agent không tự khởi động lại.");
        sb.AppendLine();
        foreach (var g in new[] { TaskState.Completed, TaskState.Failed, TaskState.Skipped, TaskState.Cancelled, TaskState.Pending })
        {
            var ts = run.Tasks.Where(t => t.Status == g).ToList();
            if (ts.Count == 0) continue;
            sb.AppendLine($"[{Label(g)}]");
            foreach (var t in ts)
            {
                var detail = g == TaskState.Failed
                    ? $"{t.ErrorMessage} (mã {t.ErrorCode}, exit {t.ExitCode?.ToString() ?? "-"}, đã thử {t.RetryCount + 1} lần{(t.Retryable ? ", có thể thử lại" : "")})"
                    : t.Note ?? t.ErrorMessage ?? "";
                sb.AppendLine($"  - {t.DisplayName}: {detail}");
            }
        }
        if (run.Skipped.Count > 0)
        {
            sb.AppendLine("[Không cài (theo kế hoạch)]");
            foreach (var s in run.Skipped) sb.AppendLine($"  - {s.DisplayName}: {s.Reason}");
        }
        return sb.ToString();
    }

    private static string Label(TaskState s) => s switch
    {
        TaskState.Completed => "Thành công",
        TaskState.Failed => "Thất bại",
        TaskState.Skipped => "Bỏ qua (đã có)",
        TaskState.Cancelled => "Đã hủy",
        _ => "Chưa chạy",
    };
}
