using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using MyWorkstation.Agent.Core.Models;

namespace MyWorkstation.Agent.Core.Catalog;

/// <summary>
/// Resolves Profile appIds against the TRUSTED catalog embedded in the Agent binary at build time
/// (apps/web/data/software-catalog.json). The Profile can only reference apps; how to install them comes from here.
/// </summary>
public sealed partial class CatalogResolver
{
    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9.+_-]{0,127}$")] public static partial Regex PackageIdRx();

    private readonly Dictionary<string, CatalogApp> _apps;
    public string CatalogVersion { get; }
    public IReadOnlyCollection<CatalogApp> Apps => _apps.Values;

    private CatalogResolver(Dictionary<string, CatalogApp> apps, string version) { _apps = apps; CatalogVersion = version; }

    public CatalogApp? Resolve(string appId) => _apps.GetValueOrDefault(appId);

    public static CatalogResolver LoadEmbedded()
    {
        using var s = typeof(CatalogResolver).Assembly.GetManifestResourceStream("MyWorkstation.software-catalog.json")
            ?? throw new InvalidOperationException("Embedded catalog missing");
        using var doc = JsonDocument.Parse(s);
        return FromJson(doc.RootElement);
    }

    public static CatalogResolver FromJson(JsonElement root)
    {
        var dict = new Dictionary<string, CatalogApp>(StringComparer.Ordinal);
        foreach (var a in root.GetProperty("apps").EnumerateArray())
        {
            var install = a.GetProperty("install");
            var method = install.GetProperty("method").GetString()!;
            var packageId = install.TryGetProperty("packageId", out var p) ? p.GetString() : null;
            var supported = install.GetProperty("supportedByAgent").GetBoolean();
            // Defence in depth: an entry with a suspicious package id is never installable.
            if (packageId is not null && !PackageIdRx().IsMatch(packageId)) { supported = false; packageId = null; }
            var app = new CatalogApp(
                a.GetProperty("appId").GetString()!,
                a.GetProperty("name").GetString()!,
                a.GetProperty("resourceType").GetString()!,
                method, packageId, supported,
                install.TryGetProperty("requiresAdmin", out var ra) && ra.GetBoolean(),
                install.TryGetProperty("scope", out var sc) ? sc.GetString() : null,
                a.GetProperty("links").GetProperty("officialWebsite").GetString()!,
                a.TryGetProperty("metadata", out var md) && md.TryGetProperty("status", out var st) ? st.GetString() : null);
            dict[app.AppId] = app;
        }
        return new CatalogResolver(dict, root.TryGetProperty("catalogVersion", out var v) ? v.GetString() ?? "?" : "?");
    }
}
