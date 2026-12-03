using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MyWorkstation.Agent.Core.Models;

namespace MyWorkstation.Agent.Core.Profiles;

public sealed record ProfileLoadResult(Profile? Profile, IReadOnlyList<ValidationError> Errors, string? ContentHash)
{
    public bool Ok => Profile is not null && Errors.Count == 0;
}

/// <summary>Reads a Profile JSON file defensively: size limit, strict JSON, schema validation. Never throws on bad input.</summary>
public static class ProfileLoader
{
    public const long MaxFileBytes = 1_048_576; // 1 MiB

    private static readonly JsonDocumentOptions DocOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        MaxDepth = 16,
        AllowDuplicateProperties = false,
    };

    public static ProfileLoadResult LoadFile(string path)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists) return Fail("", $"Không tìm thấy tệp: {info.Name}");
            if (info.Length > MaxFileBytes) return Fail("", $"Tệp quá lớn ({info.Length:N0} byte); tối đa {MaxFileBytes:N0} byte");
            return LoadText(File.ReadAllText(path, Encoding.UTF8));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Fail("", $"Không đọc được tệp: {ex.Message}");
        }
    }

    public static ProfileLoadResult LoadText(string json)
    {
        if (Encoding.UTF8.GetByteCount(json) > MaxFileBytes) return Fail("", "Nội dung Profile quá lớn");
        JsonDocument doc;
        try { doc = JsonDocument.Parse(json, DocOptions); }
        catch (JsonException ex) { return Fail("", $"Tệp không phải JSON hợp lệ (dòng {ex.LineNumber + 1}): {ex.Message}"); }
        using (doc)
        {
            var errors = ProfileValidator.Validate(doc.RootElement);
            if (errors.Count > 0) return new(null, errors, null);
            return new(Map(doc.RootElement), [], Hash(json));
        }
    }

    private static Profile Map(JsonElement r)
    {
        string? Str(JsonElement e, string n) => e.TryGetProperty(n, out var v) ? v.GetString() : null;
        IReadOnlyList<string> Arr(JsonElement e, string n) => e.TryGetProperty(n, out var v) ? v.EnumerateArray().Select(x => x.GetString()!).ToList() : [];
        var plat = r.GetProperty("platform");
        var items = r.GetProperty("items").EnumerateArray().Select(i => new ProfileItem(
            i.GetProperty("appId").GetString()!, i.GetProperty("resourceType").GetString()!,
            i.GetProperty("selected").GetBoolean(), i.GetProperty("install").GetBoolean())).ToList();
        return new Profile(
            Str(r, "schemaVersion")!, Str(r, "profileId")!, Str(r, "name")!, Str(r, "description"),
            DateTimeOffset.Parse(Str(r, "createdAt")!, CultureInfo.InvariantCulture),
            DateTimeOffset.Parse(Str(r, "updatedAt")!, CultureInfo.InvariantCulture),
            Arr(r, "occupations"), Str(r, "tier"), Str(plat, "os")!, Arr(plat, "architecture"), items);
    }

    private static string Hash(string s) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(s)))[..16];

    private static ProfileLoadResult Fail(string path, string msg) => new(null, [new ValidationError(path, msg)], null);
}
