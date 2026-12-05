using MyWorkstation.Agent.Core.Logging;

namespace MyWorkstation.Agent.Core.Prerequisites;

/// <summary>
/// Prerequisite phase: make sure WinGet (App Installer) works before the Agent unlocks installation.
/// check → (register existing) → resolve official release → download → verify digest + Microsoft signature
/// → install for the current user → refresh PATH → verify `winget --version` → (fallback: WinGet.Client module).
/// Never throws for expected failures; returns a PrereqResult with a Vietnamese reason.
/// </summary>
public sealed class PrereqRunner(IPrereqEnvironment env, IRunLogger log)
{
    public static readonly TimeSpan VerifyDelay = TimeSpan.FromSeconds(3);
    public const int VerifyAttempts = 5;

    public async Task<PrereqResult> RunAsync(PrereqOptions options, IProgress<PrereqProgress>? progress, CancellationToken ct)
    {
        void Step(string stage, string detail = "", double? fraction = null) { log.Info($"[{stage}] {detail}".TrimEnd()); progress?.Report(new PrereqProgress(stage, detail, fraction)); }
        try
        {
            Step("Kiểm tra", "Đang kiểm tra máy và WinGet…");
            var facts = await env.GatherFactsAsync(ct);
            log.Info($"Máy: Windows build {facts.OsBuild} {facts.Architecture}, edition={facts.EditionId ?? "?"}, admin={facts.IsElevated}, mạng={facts.InternetAvailable}, trống {facts.FreeTempBytes / 1024 / 1024} MB, App Installer={facts.AppInstallerPackageVersion ?? "chưa có"}, winget={(facts.WinGet.Working ? facts.WinGet.Version : "chưa chạy được")} {facts.WinGet.Detail}");
            var plan = PrereqPlanner.Decide(facts);
            foreach (var i in plan.Issues) log.Info($"{i.Severity}: {i.Code}: {i.Message}");

            switch (plan.Outcome)
            {
                case PrereqOutcome.Ready:
                    return new(PrereqStatus.Ready, $"WinGet đã sẵn sàng ({facts.WinGet.Version}).", plan.Issues, facts.WinGet.Version, facts.WinGet.Path);
                case PrereqOutcome.Blocked:
                    return new(PrereqStatus.Blocked, string.Join(" ", plan.Blockers.Select(b => b.Message)), plan.Issues, FailureCode: plan.Blockers.First().Code);
            }
            if (options.CheckOnly)
                return new(PrereqStatus.NeedsInstall, $"Máy chưa có WinGet. Cần cài App Installer và thư viện đi kèm (tải khoảng {PrereqPlanner.ApproxDownloadMb} MB từ GitHub chính thức của Microsoft).", plan.Issues);

            // 1) Cheap fix: App Installer is present but not registered / alias missing.
            if (plan.TryRegisterExisting)
            {
                Step("Đăng ký lại", "Đã có App Installer, đang đăng ký lại cho tài khoản này…");
                var reg = await env.RegisterExistingAsync(ct);
                log.Info($"RegisterExisting: ok={reg.Ok} {reg.Message}");
                if (reg.Ok && await VerifyAsync(Step, ct) is { Working: true } p0) return Done(p0, plan);
            }

            // 2) Official release → verified install.
            var primary = await InstallFromOfficialReleaseAsync(facts, Step, ct);
            if (primary.ok && await VerifyAsync(Step, ct) is { Working: true } p1) return Done(p1, plan);
            var failure = primary.ok ? new PrereqFailure("verify.failed", "Đã cài xong nhưng 'winget --version' vẫn không chạy được. Hãy đăng xuất/đăng nhập lại Windows hoặc khởi động lại máy rồi mở lại Agent.", false, true) : primary.failure!;

            // Verification / signature / hash failures are security stops: never "fall back" around them.
            if (options.AllowFallback && failure.AllowFallback)
            {
                Step("Dự phòng", "Thử cách dự phòng: module Microsoft.WinGet.Client (Repair-WinGetPackageManager)…");
                var fb = await env.RepairWithModuleAsync(ct);
                log.Info($"Fallback: ok={fb.Ok} {fb.Message}");
                if (fb.Ok && await VerifyAsync(Step, ct) is { Working: true } p2) return Done(p2, plan);
                if (!fb.Ok) failure = failure with { Message = failure.Message + " Cách dự phòng cũng không thành công: " + (fb.Message ?? "không rõ lý do") };
            }
            return new(PrereqStatus.Failed, failure.Message, plan.Issues, FailureCode: failure.Code, NeedsElevation: failure.NeedsElevation && !facts.IsElevated, Retryable: failure.Retryable);
        }
        catch (OperationCanceledException)
        {
            return new(PrereqStatus.Cancelled, "Đã hủy.", [], Retryable: true);
        }
        catch (PrereqException ex)
        {
            log.Error($"{ex.Code}: {ex.Message}");
            return new(PrereqStatus.Failed, ex.Message, [], FailureCode: ex.Code, Retryable: ex.Retryable);
        }
        catch (Exception ex)
        {
            log.Error($"Lỗi không mong muốn: {ex}");
            return new(PrereqStatus.Failed, $"Lỗi không mong muốn: {ex.Message}", [], FailureCode: "unexpected", Retryable: true);
        }
    }

    private sealed record PrereqFailure(string Code, string Message, bool NeedsElevation, bool Retryable, bool AllowFallback = true);

    private PrereqResult Done(WinGetProbe p, PrereqPlan plan)
    {
        log.Info($"WinGet chạy được: {p.Version} ({p.Path})");
        return new(PrereqStatus.Installed, $"Đã cài và kiểm tra xong WinGet ({p.Version}).", plan.Issues, p.Version, p.Path);
    }

    private async Task<(bool ok, PrereqFailure? failure)> InstallFromOfficialReleaseAsync(PrereqFacts facts, Action<string, string, double?> step, CancellationToken ct)
    {
        step("Tìm bản phát hành", "Đang lấy thông tin bản WinGet mới nhất từ github.com/microsoft/winget-cli…", null);
        WinGetRelease release;
        try { release = WinGetRelease.Parse(await env.FetchLatestReleaseJsonAsync(ct)); }
        catch (PrereqException ex) when (ex.Code is "release.bad_json" or "release.rate_limited" or "release.http")
        {
            log.Warn($"Không đọc được API GitHub ({ex.Code}): {ex.Message}. Dùng địa chỉ 'latest' cố định (không có mã băm để đối chiếu; chữ ký Microsoft vẫn bắt buộc).");
            release = WinGetRelease.FromLatestRedirect();
        }
        catch (PrereqException ex) when (ex.Code.StartsWith("release.", StringComparison.Ordinal))
        {
            return (false, new PrereqFailure(ex.Code, ex.Message, false, false, AllowFallback: false));
        }
        log.Info($"Bản WinGet: {release.Tag}");

        var dir = env.CreateTempDirectory();
        try
        {
            var bundlePath = Path.Combine(dir, WinGetRelease.BundleName);
            var depsZip = Path.Combine(dir, WinGetRelease.DependenciesName);
            foreach (var (asset, path, max, label) in new[] { (release.Bundle, bundlePath, WinGetRelease.MaxBundleBytes, "App Installer"), (release.Dependencies, depsZip, WinGetRelease.MaxDependenciesBytes, "thư viện đi kèm") })
            {
                var sizeText = asset.Size > 0 ? $" ({asset.Size / 1024 / 1024} MB)" : "";
                step($"Tải {label}", $"Đang tải {asset.Name}{sizeText}…", 0);
                var dl = new Progress<DownloadProgress>(d => step($"Tải {label}", $"{d.Bytes / 1024 / 1024} MB" + (d.Total is > 0 ? $" / {d.Total / 1024 / 1024} MB" : ""), d.Total is > 0 ? (double)d.Bytes / d.Total : null));
                try { await env.DownloadAsync(asset.Url, path, max, new SyncProgress<DownloadProgress>(d => ((IProgress<DownloadProgress>)dl).Report(d)), ct); }
                catch (PrereqException ex) { return (false, new PrereqFailure(ex.Code, $"Tải {asset.Name} thất bại: {ex.Message}", false, ex.Retryable || ex.Code.StartsWith("download.", StringComparison.Ordinal))); }
                if (asset.Sha256 is { } expected)
                {
                    var actual = await Hashing.Sha256Async(path, ct);
                    if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
                        return (false, new PrereqFailure("hash.mismatch", $"Mã băm SHA-256 của {asset.Name} không khớp với GitHub (nhận {actual[..12]}…, cần {expected[..12]}…) — đã dừng vì an toàn, không cài.", false, true, AllowFallback: false));
                    log.Info($"SHA-256 khớp: {asset.Name}");
                }
                else log.Warn($"Không có mã băm công bố cho {asset.Name}; chỉ dựa vào chữ ký số Microsoft.");
            }

            step("Giải nén", "Đang giải nén thư viện đi kèm…", null);
            IReadOnlyList<string> deps;
            try { deps = ZipSafety.ExtractDependencies(depsZip, facts.Architecture, Path.Combine(dir, "deps")); }
            catch (PrereqException ex) { return (false, new PrereqFailure(ex.Code, ex.Message, false, false, AllowFallback: false)); }
            catch (Exception ex) when (ex is InvalidDataException or IOException) { return (false, new PrereqFailure("zip.invalid", $"Tệp thư viện đi kèm bị lỗi: {ex.Message}", false, true)); }
            log.Info($"Thư viện: {string.Join(", ", deps.Select(Path.GetFileName))}");

            foreach (var file in deps.Prepend(bundlePath))
            {
                step("Kiểm tra chữ ký", Path.GetFileName(file), null);
                var sig = await env.GetSignatureAsync(file, ct);
                log.Info($"Chữ ký {Path.GetFileName(file)}: {sig.Status} / {sig.Subject}");
                if (!SignatureVerdict.IsTrustedMicrosoft(sig, out var reason))
                    return (false, new PrereqFailure("signature.untrusted", $"{Path.GetFileName(file)}: {reason} Đã dừng vì an toàn, không cài.", false, false, AllowFallback: false));
            }

            step("Cài đặt", "Đang cài App Installer và thư viện đi kèm (có thể mất vài phút)…", null);
            var res = await env.InstallPackagesAsync(bundlePath, deps, ct);
            log.Info($"InstallPackages: ok={res.Ok} hr={(res.HResult is { } h ? $"0x{h:X8}" : "-")} kind={res.Kind} {res.Message}");
            if (res.Ok || res.Kind == AppxErrorKind.HigherVersionInstalled) return (true, null);
            return (false, new PrereqFailure("install.failed", $"{AppxErrors.Describe(res.Kind)} ({res.Message ?? "không rõ chi tiết"})", NeedsElevation: res.Kind == AppxErrorKind.AccessDenied, Retryable: res.Kind is AppxErrorKind.InUse or AppxErrorKind.ServiceProblem or AppxErrorKind.AccessDenied or AppxErrorKind.Unknown, AllowFallback: res.Kind != AppxErrorKind.AccessDenied));
        }
        finally { try { env.DeleteDirectory(dir); } catch (Exception ex) { log.Warn($"Không xóa được thư mục tạm: {ex.Message}"); } }
    }

    /// <summary>After install the alias can lag behind: refresh PATH and retry a few times.</summary>
    private async Task<WinGetProbe> VerifyAsync(Action<string, string, double?> step, CancellationToken ct)
    {
        WinGetProbe last = WinGetProbe.NotFound();
        for (var i = 1; i <= VerifyAttempts; i++)
        {
            step("Kiểm tra WinGet", $"Chạy 'winget --version' (lần {i}/{VerifyAttempts})…", null);
            env.RefreshProcessPath();
            last = await env.ProbeWinGetAsync(ct);
            if (last.Working) return last;
            log.Info($"winget chưa chạy được: {last.Detail}");
            if (i < VerifyAttempts) await env.DelayAsync(VerifyDelay, ct);
        }
        return last;
    }

    private sealed class SyncProgress<T>(Action<T> a) : IProgress<T> { public void Report(T value) => a(value); }
}

public static class Hashing
{
    public static async Task<string> Sha256Async(string path, CancellationToken ct)
    {
        await using var s = File.OpenRead(path);
        return Convert.ToHexStringLower(await System.Security.Cryptography.SHA256.HashDataAsync(s, ct));
    }
}
