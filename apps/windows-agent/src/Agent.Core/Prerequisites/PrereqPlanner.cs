namespace MyWorkstation.Agent.Core.Prerequisites;

/// <summary>Pure decision logic: given machine facts, is WinGet ready, installable, or impossible here?</summary>
public static class PrereqPlanner
{
    public const int MinWindows10Build = 17763;                 // Windows 10 1809
    public const long MinFreeTempBytes = 1L * 1024 * 1024 * 1024; // download ~315 MB + extraction + installers
    public const int ApproxDownloadMb = 320;

    public static PrereqPlan Decide(PrereqFacts f)
    {
        var issues = new List<PrereqIssue>();
        if (!f.IsWindows)
        {
            issues.Add(new("os.not_windows", IssueSeverity.Blocker, "Agent chỉ chạy trên Windows."));
            return new(PrereqOutcome.Blocked, issues, false);
        }
        if (f.WinGet.Working)
        {
            if (f.IsElevated) issues.Add(new("admin.elevated", IssueSeverity.Info, "Agent đang chạy với quyền quản trị. Không bắt buộc — nên chạy bằng quyền thường."));
            return new(PrereqOutcome.Ready, issues, false);
        }

        if (f.OsBuild < MinWindows10Build)
            issues.Add(new("os.too_old", IssueSeverity.Blocker, $"WinGet cần Windows 10 phiên bản 1809 (build {MinWindows10Build}) trở lên; máy này là build {f.OsBuild}. Hãy cập nhật Windows."));
        if (f.Architecture is not ("x64" or "arm64"))
            issues.Add(new("arch.unsupported", IssueSeverity.Blocker, $"Kiến trúc '{f.Architecture}' không được hỗ trợ (cần Windows 64-bit)."));
        if (!f.AppxServiceAvailable)
            issues.Add(new("appx.missing", IssueSeverity.Blocker, "Windows trên máy này không có dịch vụ cài gói ứng dụng (AppX Deployment Service) nên không thể cài App Installer/WinGet. Thường gặp ở bản Windows rút gọn."));
        if (!f.InternetAvailable)
            issues.Add(new("network.offline", IssueSeverity.Blocker, "Không có kết nối Internet tới github.com. Cần mạng để tải App Installer (~" + ApproxDownloadMb + " MB) từ nguồn chính thức của Microsoft."));
        if (f.FreeTempBytes < MinFreeTempBytes)
            issues.Add(new("disk.low", IssueSeverity.Blocker, $"Ổ chứa thư mục tạm chỉ còn {f.FreeTempBytes / 1024 / 1024} MB trống; cần ít nhất {MinFreeTempBytes / 1024 / 1024} MB."));
        if (f.IsLtscOrServer)
            issues.Add(new("edition.ltsc", IssueSeverity.Warning, $"Phiên bản Windows '{f.EditionId}' (LTSC/Server/IoT) không có Microsoft Store và không được Microsoft hỗ trợ chính thức cho WinGet. Agent sẽ thử cài trực tiếp từ gói chính thức, nhưng có thể không thành công."));
        if (f.IsElevated)
            issues.Add(new("admin.elevated", IssueSeverity.Info, "Agent đang chạy với quyền quản trị. App Installer sẽ được cài cho tài khoản Windows hiện tại."));

        var blocked = issues.Any(i => i.Severity == IssueSeverity.Blocker);
        return new(blocked ? PrereqOutcome.Blocked : PrereqOutcome.NeedsInstall, issues, TryRegisterExisting: f.AppInstallerPackageVersion is not null);
    }
}
