using MyWorkstation.Agent.Core.Abstractions;
using MyWorkstation.Agent.Core.Models;

namespace MyWorkstation.Agent.Core.Planning;

public enum PlanAction
{
    Install,
    SkipAlreadyInstalled,
    SkipNotRequested,       // install=false in the profile (bookmark / reference)
    SkipNotSupported,       // catalog says the Agent cannot install it (manual / extension / web)
    SkipUnknownApp,         // appId not in the trusted catalog
    SkipIncompatible,       // e.g. resourceType mismatch or deprecated entry
}

public sealed record PlanEntry(string AppId, string DisplayName, PlanAction Action, string Reason, bool RequiresAdmin, CatalogApp? App)
{
    public bool WillInstall => Action == PlanAction.Install;
}

public enum Severity { Info, Warning, Blocker }
public sealed record SystemCheck(string Code, Severity Severity, string Message);

public sealed record InstallationPlan(Profile Profile, SystemInfo System, IReadOnlyList<SystemCheck> Checks, IReadOnlyList<PlanEntry> Entries)
{
    public bool IsBlocked => Checks.Any(c => c.Severity == Severity.Blocker);
    public IEnumerable<PlanEntry> ToInstall => Entries.Where(e => e.WillInstall);
    public bool AnyRequiresAdmin => ToInstall.Any(e => e.RequiresAdmin);
}
