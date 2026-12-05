using System.Text.Json;
using System.Text.RegularExpressions;

namespace MyWorkstation.Agent.Core.Prerequisites;

public sealed record ReleaseAsset(string Name, Uri Url, long Size, string? Sha256);

public sealed partial record WinGetRelease(string Tag, ReleaseAsset Bundle, ReleaseAsset Dependencies)
{
    public const string BundleName = "Microsoft.DesktopAppInstaller_8wekyb3d8bbwe.msixbundle";
    public const string DependenciesName = "DesktopAppInstaller_Dependencies.zip";
    public const string LatestApiUrl = "https://api.github.com/repos/microsoft/winget-cli/releases/latest";
    public const long MaxBundleBytes = 500L * 1024 * 1024;
    public const long MaxDependenciesBytes = 250L * 1024 * 1024;

    /// <summary>Only github.com/microsoft/winget-cli release downloads are accepted (GitHub then redirects to its own CDN).</summary>
    public static bool IsOfficialUrl(Uri u) =>
        u.Scheme == Uri.UriSchemeHttps && u.Host == "github.com" && u.IsDefaultPort &&
        u.AbsolutePath.StartsWith("/microsoft/winget-cli/releases/", StringComparison.Ordinal) &&
        !u.AbsolutePath.Contains("..", StringComparison.Ordinal) && string.IsNullOrEmpty(u.UserInfo);

    /// <summary>Fallback when the GitHub API is rate-limited: stable "latest" redirect URLs (no digest available).</summary>
    public static WinGetRelease FromLatestRedirect() => new("latest",
        new ReleaseAsset(BundleName, new Uri($"https://github.com/microsoft/winget-cli/releases/latest/download/{BundleName}"), 0, null),
        new ReleaseAsset(DependenciesName, new Uri($"https://github.com/microsoft/winget-cli/releases/latest/download/{DependenciesName}"), 0, null));

    [GeneratedRegex("^sha256:([0-9a-fA-F]{64})$")] private static partial Regex DigestRx();

    public static WinGetRelease Parse(string json)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(json); }
        catch (JsonException) { throw new PrereqException("release.bad_json", "Phản hồi từ GitHub không đọc được."); }
        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
                throw new PrereqException("release.bad_json", "Phản hồi từ GitHub thiếu danh sách tệp phát hành.");
            var tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "?" : "?";
            if (root.TryGetProperty("prerelease", out var pre) && pre.ValueKind == JsonValueKind.True)
                throw new PrereqException("release.prerelease", "Bản phát hành mới nhất là bản thử nghiệm — dừng vì an toàn.");
            return new WinGetRelease(tag, Pick(assets, BundleName, MaxBundleBytes), Pick(assets, DependenciesName, MaxDependenciesBytes));
        }
    }

    private static ReleaseAsset Pick(JsonElement assets, string name, long maxBytes)
    {
        foreach (var a in assets.EnumerateArray())
        {
            if (!a.TryGetProperty("name", out var n) || n.GetString() != name) continue;
            var urlText = a.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
            if (!Uri.TryCreate(urlText, UriKind.Absolute, out var url) || !IsOfficialUrl(url))
                throw new PrereqException("release.untrusted_url", $"Địa chỉ tải của '{name}' không phải nguồn chính thức (github.com/microsoft/winget-cli): {urlText}");
            var size = a.TryGetProperty("size", out var s) && s.TryGetInt64(out var sz) ? sz : 0;
            if (size > maxBytes) throw new PrereqException("release.too_large", $"'{name}' lớn bất thường ({size / 1024 / 1024} MB) — dừng vì an toàn.");
            string? sha = null;
            if (a.TryGetProperty("digest", out var d) && d.ValueKind == JsonValueKind.String && DigestRx().Match(d.GetString()!) is { Success: true } m)
                sha = m.Groups[1].Value.ToLowerInvariant();
            return new ReleaseAsset(name, url, size, sha);
        }
        throw new PrereqException("release.asset_missing", $"Bản phát hành WinGet không có tệp '{name}'.");
    }
}
