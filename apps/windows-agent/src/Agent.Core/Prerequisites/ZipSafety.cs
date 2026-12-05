using System.IO.Compression;
using System.Text.RegularExpressions;

namespace MyWorkstation.Agent.Core.Prerequisites;

/// <summary>Extracts only the dependency packages for one architecture from DesktopAppInstaller_Dependencies.zip. No path traversal, size capped.</summary>
public static partial class ZipSafety
{
    public const long MaxEntryBytes = 200L * 1024 * 1024;
    public const long MaxTotalBytes = 400L * 1024 * 1024;

    [GeneratedRegex(@"^(x64|arm64|x86)/([A-Za-z0-9._+-]{1,150}\.(appx|msix))$", RegexOptions.IgnoreCase)]
    private static partial Regex EntryRx();

    public static string? ArchFolder(string architecture) => architecture switch { "x64" => "x64", "arm64" => "arm64", _ => null };

    public static IReadOnlyList<string> ExtractDependencies(string zipPath, string architecture, string destDir)
    {
        var folder = ArchFolder(architecture) ?? throw new PrereqException("arch.unsupported", $"Kiến trúc '{architecture}' không được hỗ trợ.");
        Directory.CreateDirectory(destDir);
        var outFiles = new List<string>();
        long total = 0;
        using var zip = ZipFile.OpenRead(zipPath);
        foreach (var e in zip.Entries)
        {
            var name = e.FullName.Replace('\\', '/');
            var m = EntryRx().Match(name);
            if (!m.Success || !m.Groups[1].Value.Equals(folder, StringComparison.OrdinalIgnoreCase)) continue;
            if (e.Length > MaxEntryBytes || (total += e.Length) > MaxTotalBytes) throw new PrereqException("zip.too_large", "Tệp phụ thuộc quá lớn bất thường — dừng vì an toàn.");
            var dest = Path.Combine(destDir, m.Groups[2].Value);
            if (!Path.GetFullPath(dest).StartsWith(Path.GetFullPath(destDir) + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                throw new PrereqException("zip.traversal", "Đường dẫn trong tệp zip không hợp lệ.");
            e.ExtractToFile(dest, overwrite: true);
            outFiles.Add(dest);
        }
        return outFiles.Order(StringComparer.Ordinal).ToList();
    }
}

public sealed class PrereqException(string code, string message, bool retryable = false) : Exception(message)
{
    public string Code { get; } = code;
    public bool Retryable { get; } = retryable;
}
