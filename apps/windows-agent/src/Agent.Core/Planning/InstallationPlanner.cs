using MyWorkstation.Agent.Core.Abstractions;
using MyWorkstation.Agent.Core.Catalog;
using MyWorkstation.Agent.Core.Models;

namespace MyWorkstation.Agent.Core.Planning;

/// <summary>Turns a validated Profile + system facts into an ordered plan. Performs no installation.</summary>
public sealed class InstallationPlanner(CatalogResolver catalog, IAdapterRegistry adapters)
{
    public const long MinFreeDiskBytes = 2L * 1024 * 1024 * 1024;   // blocker below 2 GiB
    public const long WarnFreeDiskBytes = 10L * 1024 * 1024 * 1024; // warning below 10 GiB

    public IReadOnlyList<SystemCheck> CheckSystem(Profile profile, SystemInfo sys)
    {
        var checks = new List<SystemCheck>();
        if (!sys.IsWindows) checks.Add(new("os.not_windows", Severity.Blocker, "Agent chỉ cài đặt trên Windows."));
        else if (!sys.IsSupportedWindows) checks.Add(new("os.too_old", Severity.Blocker, $"Cần Windows 10 1809 (build {SystemInfo.MinWindows10Build}) trở lên; máy này build {sys.OsBuild}."));
        if (!profile.Architecture.Contains(sys.Architecture))
            checks.Add(new("arch.mismatch", Severity.Blocker, $"Profile dành cho {string.Join("/", profile.Architecture)}, máy này là {sys.Architecture}."));
        if (!sys.WinGetAvailable) checks.Add(new("winget.missing", Severity.Blocker, "Không tìm thấy WinGet. Agent sẽ tự kiểm tra và cài App Installer/WinGet khi mở (bước 'Chuẩn bị WinGet'); hoặc chạy: MyWorkstation.Agent.exe --install-prereqs. Xong bước đó mới cài được ứng dụng."));
        if (!sys.NetworkAvailable) checks.Add(new("network.offline", Severity.Warning, "Không phát hiện kết nối mạng. Việc tải gói sẽ thất bại cho đến khi có mạng."));
        if (sys.FreeDiskBytes < MinFreeDiskBytes) checks.Add(new("disk.low", Severity.Blocker, $"Ổ hệ thống chỉ còn {Gb(sys.FreeDiskBytes)} trống; cần tối thiểu {Gb(MinFreeDiskBytes)}."));
        else if (sys.FreeDiskBytes < WarnFreeDiskBytes) checks.Add(new("disk.warn", Severity.Warning, $"Ổ hệ thống còn {Gb(sys.FreeDiskBytes)} trống; một số ứng dụng lớn có thể không đủ chỗ."));
        if (sys.IsElevated) checks.Add(new("admin.elevated", Severity.Info, "Agent đang chạy với quyền quản trị. Không cần thiết — nên chạy quyền thường."));
        return checks;
    }

    public async Task<InstallationPlan> CreatePlanAsync(Profile profile, SystemInfo sys, CancellationToken ct, IProgress<string>? progress = null)
    {
        var checks = CheckSystem(profile, sys);
        var canDetect = sys.IsWindows && sys.WinGetAvailable;
        var entries = new List<PlanEntry>();
        foreach (var item in profile.Items)
        {
            ct.ThrowIfCancellationRequested();
            var app = catalog.Resolve(item.AppId);
            if (app is null) { entries.Add(new(item.AppId, item.AppId, PlanAction.SkipUnknownApp, "Không có trong catalog tin cậy của Agent (có thể Profile mới hơn Agent).", false, null)); continue; }
            if (!item.Selected || !item.Install) { entries.Add(new(app.AppId, app.Name, PlanAction.SkipNotRequested, item.Selected ? "Chỉ lưu tham khảo (không yêu cầu cài)." : "Không được chọn.", false, app)); continue; }
            if (!app.IsActive) { entries.Add(new(app.AppId, app.Name, PlanAction.SkipIncompatible, "Mục đã ngừng hỗ trợ trong catalog.", false, app)); continue; }
            if (item.ResourceType != app.ResourceType) { entries.Add(new(app.AppId, app.Name, PlanAction.SkipIncompatible, $"resourceType '{item.ResourceType}' không khớp catalog ('{app.ResourceType}').", false, app)); continue; }
            var adapter = app.SupportedByAgent && app.IsInstallableResource ? adapters.For(app) : null;
            if (adapter is null) { entries.Add(new(app.AppId, app.Name, PlanAction.SkipNotSupported, NotSupportedReason(app), false, app)); continue; }

            if (canDetect)
            {
                progress?.Report($"Kiểm tra {app.Name}…");
                var det = await adapter.DetectAsync(app, ct);
                if (det.State == DetectionState.Installed) { entries.Add(new(app.AppId, app.Name, PlanAction.SkipAlreadyInstalled, "Đã cài trên máy" + (det.Detail is null ? "." : $" ({det.Detail})."), app.RequiresAdmin, app)); continue; }
            }
            entries.Add(new(app.AppId, app.Name, PlanAction.Install, $"Cài qua {adapter.Method}: {app.PackageId}" + (app.RequiresAdmin ? " — Windows sẽ hỏi quyền quản trị (UAC)." : ""), app.RequiresAdmin, app));
        }
        // Order: apps that do not need admin first, so UAC prompts are grouped at the end; stable otherwise.
        var ordered = entries.Where(e => e.WillInstall).OrderBy(e => e.RequiresAdmin).Concat(entries.Where(e => !e.WillInstall)).ToList();
        return new InstallationPlan(profile, sys, checks, ordered);
    }

    private static string NotSupportedReason(CatalogApp app) => app.ResourceType switch
    {
        "web_service" => "Website/Web Service: chỉ lưu bookmark, Agent không cài.",
        "chrome_extension" => "Chrome Extension: cài thủ công từ Chrome Web Store.",
        _ => $"Agent chưa hỗ trợ cài tự động. Cài thủ công từ {app.OfficialWebsite}",
    };

    private static string Gb(long b) => $"{b / 1024d / 1024 / 1024:0.#} GB";
}
