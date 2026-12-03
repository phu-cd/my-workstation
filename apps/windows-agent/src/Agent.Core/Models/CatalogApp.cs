namespace MyWorkstation.Agent.Core.Models;

/// <summary>Subset of a trusted catalog entry the Agent needs. Never contains commands or URLs to execute.</summary>
public sealed record CatalogApp(
    string AppId,
    string Name,
    string ResourceType,
    string InstallMethod,
    string? PackageId,
    bool SupportedByAgent,
    bool RequiresAdmin,
    string? Scope,
    string OfficialWebsite,
    string? Status)
{
    public bool IsInstallableResource => ResourceType is "desktop_app" or "system_utility";
    public bool IsActive => Status is null or "active";
}
