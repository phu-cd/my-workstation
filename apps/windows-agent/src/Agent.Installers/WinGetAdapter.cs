using MyWorkstation.Agent.Core.Abstractions;
using MyWorkstation.Agent.Core.Catalog;
using MyWorkstation.Agent.Core.Models;

namespace MyWorkstation.Agent.Installers;

/// <summary>
/// Installs packages through the Windows Package Manager CLI. The command line is built ONLY from a fixed
/// argument template + the catalog packageId (validated against a strict regex). Nothing from the Profile
/// is ever passed to the process. No shell is involved (IProcessRunner uses ArgumentList).
/// </summary>
public sealed class WinGetAdapter(IProcessRunner runner, Func<string> wingetExeProvider) : IInstallerAdapter
{
    public WinGetAdapter(IProcessRunner runner, string wingetExe = "winget") : this(runner, () => wingetExe) { }
    private string wingetExe => wingetExeProvider();
    public string Method => "winget";
    public static readonly TimeSpan DetectTimeout = TimeSpan.FromMinutes(2);

    public bool CanHandle(CatalogApp app) =>
        app.InstallMethod == Method && app.PackageId is { } id && CatalogResolver.PackageIdRx().IsMatch(id);

    public static IReadOnlyList<string> ListArguments(string packageId) =>
        ["list", "--id", Checked(packageId), "--exact", "--source", "winget", "--accept-source-agreements", "--disable-interactivity"];

    public static IReadOnlyList<string> InstallArguments(string packageId, string? scope, bool acceptPackageAgreements)
    {
        var args = new List<string> { "install", "--id", Checked(packageId), "--exact", "--source", "winget", "--silent", "--disable-interactivity", "--accept-source-agreements" };
        // Spec §7.5: never accept publisher agreements on the user's behalf. Only pass the flag after the user
        // explicitly ticked the agreement box on the confirmation screen.
        if (acceptPackageAgreements) args.Add("--accept-package-agreements");
        if (scope is "user" or "machine") { args.Add("--scope"); args.Add(scope); }
        return args;
    }

    private static string Checked(string packageId) =>
        CatalogResolver.PackageIdRx().IsMatch(packageId) ? packageId : throw new ArgumentException($"Refusing unsafe packageId '{packageId}'");

    public async Task<DetectionResult> DetectAsync(CatalogApp app, CancellationToken ct)
    {
        if (!CanHandle(app)) return new(DetectionState.Unknown, "adapter cannot handle app");
        var r = await runner.RunAsync(wingetExe, ListArguments(app.PackageId!), DetectTimeout, ct);
        if (r.TimedOut) return new(DetectionState.Unknown, "winget list timeout");
        if (r.ExitCode == 0 && r.StdOut.Contains(app.PackageId!, StringComparison.OrdinalIgnoreCase))
            return new(DetectionState.Installed, ExtractVersion(r.StdOut, app.PackageId!));
        if (r.ExitCode == WinGetCodes.NoApplicationsFound || r.ExitCode == 0) return new(DetectionState.NotInstalled);
        return new(DetectionState.Unknown, $"winget list exit {r.ExitCode}");
    }

    public async Task<InstallResult> InstallAsync(CatalogApp app, InstallContext ctx, CancellationToken ct)
    {
        if (!CanHandle(app)) return new(InstallOutcome.Failed, null, "not_supported", "Adapter không hỗ trợ ứng dụng này.", false);
        var args = InstallArguments(app.PackageId!, app.Scope, ctx.PackageAgreementsAccepted);
        ctx.Log($"winget {string.Join(' ', args)}");
        var r = await runner.RunAsync(wingetExe, args, ctx.Timeout, ct);
        if (r.Cancelled) return new(InstallOutcome.Cancelled, null, "cancelled", "Đã hủy.", true);
        if (r.TimedOut) return new(InstallOutcome.Failed, null, "timeout", $"Quá thời gian chờ ({ctx.Timeout.TotalMinutes:0} phút).", true);
        var tail = Tail(r.StdOut + "\n" + r.StdErr);
        if (!string.IsNullOrWhiteSpace(tail)) ctx.Log(tail);
        return WinGetCodes.Classify(r.ExitCode);
    }

    private static string? ExtractVersion(string stdout, string packageId)
    {
        var line = stdout.Split('\n').FirstOrDefault(l => l.Contains(packageId, StringComparison.OrdinalIgnoreCase));
        if (line is null) return null;
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var idx = Array.FindIndex(parts, p => p.Equals(packageId, StringComparison.OrdinalIgnoreCase));
        return idx >= 0 && idx + 1 < parts.Length ? $"phiên bản {parts[idx + 1]}" : null;
    }

    private static string Tail(string s)
    {
        var lines = s.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(l => l.Length > 2 && !l.All(c => c is '-' or '\\' or '|' or '/' or '█' or '▒' or ' ')).ToList();
        return string.Join(" | ", lines.TakeLast(4));
    }
}

/// <summary>WinGet HRESULT exit codes (https://github.com/microsoft/winget-cli/blob/master/doc/windows/package-manager/winget/returnCodes.md).</summary>
public static class WinGetCodes
{
    public const int NoApplicationsFound = unchecked((int)0x8A150014);
    public const int DownloadFailed = unchecked((int)0x8A150008);
    public const int NoApplicableInstaller = unchecked((int)0x8A150010);
    public const int HashMismatch = unchecked((int)0x8A150011);
    public const int BlockedByPolicy = unchecked((int)0x8A15003A);
    public const int PackageAgreementsNotAccepted = unchecked((int)0x8A150041);
    public const int SourceAgreementsNotAccepted = unchecked((int)0x8A150046);
    public const int InstallerProhibitsElevation = unchecked((int)0x8A150056);
    public const int PackageAlreadyInstalled = unchecked((int)0x8A150061);
    public const int ServiceUnavailable = unchecked((int)0x8A15006D);
    public const int UpdateNotApplicable = unchecked((int)0x8A15002B);
    public const int CtrlSignal = unchecked((int)0x8A150005);
    public const int InstallPackageInUse = unchecked((int)0x8A150101);
    public const int InstallInProgress = unchecked((int)0x8A150102);
    public const int InstallFileInUse = unchecked((int)0x8A150103);
    public const int InstallMissingDependency = unchecked((int)0x8A150104);
    public const int InstallDiskFull = unchecked((int)0x8A150105);
    public const int InstallInsufficientMemory = unchecked((int)0x8A150106);
    public const int InstallNoNetwork = unchecked((int)0x8A150107);
    public const int InstallContactSupport = unchecked((int)0x8A150108);
    public const int RebootRequiredToFinish = unchecked((int)0x8A150109);
    public const int RebootRequiredForInstall = unchecked((int)0x8A15010A);
    public const int RebootInitiated = unchecked((int)0x8A15010B);
    public const int CancelledByUser = unchecked((int)0x8A15010C);
    public const int InstallAlreadyInstalled = unchecked((int)0x8A15010D);
    public const int InstallDowngrade = unchecked((int)0x8A15010E);
    public const int InstallBlockedByPolicy = unchecked((int)0x8A15010F);
    public const int CommandRequiresAdmin = unchecked((int)0x8A150019);
    public const int ElevationCancelledWin32 = 1223; // ERROR_CANCELLED — user said No to UAC
    public const int MsiRebootRequired = 3010;

    public static InstallResult Classify(int exit) => exit switch
    {
        0 => new(InstallOutcome.Succeeded, 0, null, null, false),
        PackageAlreadyInstalled or InstallAlreadyInstalled or UpdateNotApplicable or InstallDowngrade
            => new(InstallOutcome.AlreadyInstalled, exit, "already_installed", "Ứng dụng đã được cài trước đó.", false),
        RebootRequiredToFinish or MsiRebootRequired or RebootInitiated
            => new(InstallOutcome.SucceededRebootRequired, exit, "reboot_required", "Cần khởi động lại để hoàn tất.", false),
        InstallNoNetwork or DownloadFailed or ServiceUnavailable
            => new(InstallOutcome.Failed, exit, "network", "Không tải được gói — kiểm tra kết nối mạng.", true, Transient: true),
        InstallInProgress => new(InstallOutcome.Failed, exit, "install_in_progress", "Một trình cài đặt khác đang chạy.", true, Transient: true),
        InstallPackageInUse or InstallFileInUse => new(InstallOutcome.Failed, exit, "app_in_use", "Ứng dụng đang chạy — hãy đóng nó rồi thử lại.", true),
        InstallDiskFull => new(InstallOutcome.Failed, exit, "disk_full", "Hết dung lượng ổ đĩa.", true),
        InstallInsufficientMemory => new(InstallOutcome.Failed, exit, "low_memory", "Không đủ bộ nhớ.", true),
        RebootRequiredForInstall => new(InstallOutcome.Failed, exit, "reboot_before_install", "Cần khởi động lại máy trước khi cài.", true),
        CancelledByUser or ElevationCancelledWin32 or CtrlSignal
            => new(InstallOutcome.Failed, exit, "cancelled_or_uac_denied", "Cài đặt bị hủy hoặc quyền quản trị (UAC) bị từ chối.", true),
        PackageAgreementsNotAccepted or SourceAgreementsNotAccepted
            => new(InstallOutcome.Failed, exit, "agreements_not_accepted", "Chưa đồng ý điều khoản của nhà phát hành.", false),
        BlockedByPolicy or InstallBlockedByPolicy => new(InstallOutcome.Failed, exit, "blocked_by_policy", "Bị chặn bởi chính sách của tổ chức (Group Policy).", false),
        CommandRequiresAdmin or InstallerProhibitsElevation => new(InstallOutcome.Failed, exit, "privilege", "Vấn đề quyền quản trị khi cài.", false),
        NoApplicationsFound => new(InstallOutcome.Failed, exit, "package_not_found", "Không tìm thấy gói trên WinGet (ID có thể đã đổi).", false),
        NoApplicableInstaller => new(InstallOutcome.Failed, exit, "no_applicable_installer", "Không có bộ cài phù hợp với máy này.", false),
        HashMismatch => new(InstallOutcome.Failed, exit, "hash_mismatch", "Hash bộ cài không khớp manifest — đã dừng vì an toàn.", false),
        InstallMissingDependency => new(InstallOutcome.Failed, exit, "missing_dependency", "Thiếu thành phần phụ thuộc.", false),
        _ => new(InstallOutcome.Failed, exit, "installer_failed", $"Trình cài đặt trả về mã lỗi 0x{exit:X8}.", false),
    };
}
