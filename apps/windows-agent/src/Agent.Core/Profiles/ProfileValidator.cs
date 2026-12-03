using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using MyWorkstation.Agent.Core.Models;

namespace MyWorkstation.Agent.Core.Profiles;

/// <summary>
/// Validates a Profile against Schema 1.0. Mirrors packages/profile-schema/profile.schema.json plus the
/// semantic rules in packages/profile-schema/index.js (semanticErrors). Both are checked against the same
/// fixture set (packages/profile-schema/examples) by the test suites, so Web and Agent cannot drift silently.
/// Never throws for bad input: every problem is reported with a JSON-pointer path.
/// </summary>
public static partial class ProfileValidator
{
    public static readonly IReadOnlySet<string> SupportedSchemaVersions = new HashSet<string> { "1.0" };

    private static readonly HashSet<string> TopLevelKeys = ["schemaVersion", "profileId", "name", "description", "createdAt", "updatedAt", "occupations", "tier", "platform", "items"];
    private static readonly HashSet<string> RequiredTop = ["schemaVersion", "profileId", "name", "createdAt", "updatedAt", "platform", "items"];
    private static readonly HashSet<string> ItemKeys = ["appId", "resourceType", "selected", "install", "options"];
    private static readonly HashSet<string> RequiredItem = ["appId", "resourceType", "selected", "install"];
    private static readonly HashSet<string> Occupations = ["office", "design", "graphics", "it"];
    private static readonly HashSet<string> Tiers = ["essential", "professional", "advanced"];
    private static readonly HashSet<string> Architectures = ["x64", "arm64"];
    public static readonly HashSet<string> ResourceTypes = ["desktop_app", "web_service", "chrome_extension", "system_utility"];

    /// <summary>Field names that indicate an attempt to smuggle executable content; reported explicitly.</summary>
    private static readonly HashSet<string> ForbiddenKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "downloadUrl", "installerUrl", "installerCommand", "installCommand", "command", "commands", "powershellScript",
        "shellCommand", "script", "scripts", "exec", "executable", "args", "arguments", "preInstall", "postInstall",
    };

    public const int MaxItems = 500;

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{2,63}$")] private static partial Regex ProfileIdRx();
    [GeneratedRegex("^[a-z0-9][a-z0-9._-]{0,63}$")] public static partial Regex AppIdRx();
    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d{1,7})?(Z|[+-]\d{2}:\d{2})$")] private static partial Regex DateTimeRx();
    [GeneratedRegex(@"\S")] private static partial Regex NonBlankRx();

    public static IReadOnlyList<ValidationError> Validate(JsonElement root)
    {
        var errors = new List<ValidationError>();
        if (root.ValueKind != JsonValueKind.Object)
        {
            errors.Add(new("", "Profile phải là một JSON object"));
            return errors;
        }

        // Version gate first: unknown versions are rejected with a clear reason (spec §6.4).
        if (!root.TryGetProperty("schemaVersion", out var sv))
        {
            errors.Add(new("/schemaVersion", "Thiếu trường bắt buộc 'schemaVersion'"));
            return errors;
        }
        if (sv.ValueKind != JsonValueKind.String)
        {
            errors.Add(new("/schemaVersion", $"schemaVersion phải là chuỗi (vd \"1.0\"), nhận được {sv.ValueKind}"));
            return errors;
        }
        if (!SupportedSchemaVersions.Contains(sv.GetString()!))
        {
            errors.Add(new("/schemaVersion", $"Phiên bản schema '{Raw(sv)}' không được hỗ trợ. Agent này hỗ trợ: {string.Join(", ", SupportedSchemaVersions)}"));
            return errors;
        }

        CheckKeys(root, "", TopLevelKeys, RequiredTop, errors);

        if (root.TryGetProperty("profileId", out var pid) && !(pid.ValueKind == JsonValueKind.String && ProfileIdRx().IsMatch(pid.GetString()!)))
            errors.Add(new("/profileId", "profileId phải gồm 3–64 ký tự a-z, 0-9, '-' và bắt đầu bằng chữ/số"));
        if (root.TryGetProperty("name", out var name) && !(name.ValueKind == JsonValueKind.String && name.GetString()!.Length is >= 1 and <= 100 && NonBlankRx().IsMatch(name.GetString()!)))
            errors.Add(new("/name", "name phải là chuỗi 1–100 ký tự, không rỗng"));
        if (root.TryGetProperty("description", out var desc) && !(desc.ValueKind == JsonValueKind.String && desc.GetString()!.Length <= 500))
            errors.Add(new("/description", "description phải là chuỗi tối đa 500 ký tự"));
        foreach (var f in new[] { "createdAt", "updatedAt" })
            if (root.TryGetProperty(f, out var dt) && !IsDateTime(dt))
                errors.Add(new($"/{f}", $"{f} phải là thời điểm ISO 8601 có múi giờ (vd 2026-12-03T10:00:00Z)"));
        if (root.TryGetProperty("occupations", out var occ)) CheckEnumArray(occ, "/occupations", Occupations, errors, minItems: 0, maxItems: 4);
        if (root.TryGetProperty("tier", out var tier) && !(tier.ValueKind == JsonValueKind.String && Tiers.Contains(tier.GetString()!)))
            errors.Add(new("/tier", $"tier phải là một trong: {string.Join(", ", Tiers)}"));

        if (root.TryGetProperty("platform", out var plat))
        {
            if (plat.ValueKind != JsonValueKind.Object) errors.Add(new("/platform", "platform phải là object"));
            else
            {
                CheckKeys(plat, "/platform", ["os", "architecture"], ["os", "architecture"], errors);
                if (plat.TryGetProperty("os", out var os) && !(os.ValueKind == JsonValueKind.String && os.GetString() == "windows"))
                    errors.Add(new("/platform/os", "Agent này chỉ hỗ trợ platform.os = \"windows\""));
                if (plat.TryGetProperty("architecture", out var arch)) CheckEnumArray(arch, "/platform/architecture", Architectures, errors, minItems: 1, maxItems: 2);
            }
        }

        if (root.TryGetProperty("items", out var items))
        {
            if (items.ValueKind != JsonValueKind.Array) errors.Add(new("/items", "items phải là mảng"));
            else
            {
                if (items.GetArrayLength() > MaxItems) errors.Add(new("/items", $"Tối đa {MaxItems} mục"));
                var seen = new HashSet<string>();
                var i = 0;
                foreach (var it in items.EnumerateArray())
                {
                    ValidateItem(it, $"/items/{i}", seen, errors);
                    i++;
                }
            }
        }
        return errors;
    }

    private static void ValidateItem(JsonElement it, string p, HashSet<string> seen, List<ValidationError> errors)
    {
        if (it.ValueKind != JsonValueKind.Object) { errors.Add(new(p, "Mỗi mục phải là object")); return; }
        CheckKeys(it, p, ItemKeys, RequiredItem, errors);
        string? appId = null;
        if (it.TryGetProperty("appId", out var a))
        {
            if (a.ValueKind == JsonValueKind.String && AppIdRx().IsMatch(a.GetString()!)) appId = a.GetString();
            else errors.Add(new($"{p}/appId", "appId không hợp lệ (chỉ a-z, 0-9, '.', '_', '-', tối đa 64 ký tự)"));
        }
        if (it.TryGetProperty("resourceType", out var rt) && !(rt.ValueKind == JsonValueKind.String && ResourceTypes.Contains(rt.GetString()!)))
            errors.Add(new($"{p}/resourceType", $"resourceType phải là một trong: {string.Join(", ", ResourceTypes)}"));
        bool? selected = null, install = null;
        if (it.TryGetProperty("selected", out var s)) { if (s.ValueKind is JsonValueKind.True or JsonValueKind.False) selected = s.GetBoolean(); else errors.Add(new($"{p}/selected", "selected phải là boolean")); }
        if (it.TryGetProperty("install", out var ins)) { if (ins.ValueKind is JsonValueKind.True or JsonValueKind.False) install = ins.GetBoolean(); else errors.Add(new($"{p}/install", "install phải là boolean")); }
        if (it.TryGetProperty("options", out var opt))
        {
            if (opt.ValueKind != JsonValueKind.Object) errors.Add(new($"{p}/options", "options phải là object"));
            else
            {
                foreach (var prop in opt.EnumerateObject())
                    errors.Add(new($"{p}/options/{prop.Name}", ForbiddenKeys.Contains(prop.Name)
                        ? $"Trường '{prop.Name}' bị cấm: Profile không được chứa lệnh, script hay URL tải về"
                        : "Schema 1.0 không định nghĩa option nào; options phải rỗng"));
            }
        }
        // Semantic rules (same as packages/profile-schema semanticErrors)
        if (appId is not null && !seen.Add(appId)) errors.Add(new($"{p}/appId", $"appId '{appId}' bị trùng"));
        if (install == true && selected != true) errors.Add(new($"{p}/install", "install=true yêu cầu selected=true"));
    }

    private static void CheckKeys(JsonElement obj, string p, HashSet<string> allowed, HashSet<string> required, List<ValidationError> errors)
    {
        foreach (var prop in obj.EnumerateObject())
        {
            if (allowed.Contains(prop.Name)) continue;
            errors.Add(new($"{p}/{prop.Name}", ForbiddenKeys.Contains(prop.Name)
                ? $"Trường '{prop.Name}' bị cấm: Profile không được chứa lệnh, script hay URL tải về"
                : $"Trường '{prop.Name}' không có trong Schema 1.0"));
        }
        foreach (var r in required)
            if (!obj.TryGetProperty(r, out _)) errors.Add(new($"{p}/{r}", $"Thiếu trường bắt buộc '{r}'"));
    }

    private static void CheckEnumArray(JsonElement el, string p, HashSet<string> allowed, List<ValidationError> errors, int minItems, int maxItems)
    {
        if (el.ValueKind != JsonValueKind.Array) { errors.Add(new(p, "phải là mảng")); return; }
        var n = el.GetArrayLength();
        if (n < minItems || n > maxItems) errors.Add(new(p, $"phải có {minItems}–{maxItems} phần tử"));
        var seen = new HashSet<string>();
        var i = 0;
        foreach (var v in el.EnumerateArray())
        {
            if (v.ValueKind != JsonValueKind.String || !allowed.Contains(v.GetString()!)) errors.Add(new($"{p}/{i}", $"giá trị không hợp lệ; cho phép: {string.Join(", ", allowed)}"));
            else if (!seen.Add(v.GetString()!)) errors.Add(new($"{p}/{i}", "giá trị bị trùng"));
            i++;
        }
    }

    private static bool IsDateTime(JsonElement el) =>
        el.ValueKind == JsonValueKind.String && DateTimeRx().IsMatch(el.GetString()!) &&
        DateTimeOffset.TryParse(el.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _);

    private static string Raw(JsonElement el) => el.ValueKind == JsonValueKind.String ? el.GetString()! : el.GetRawText();
}
