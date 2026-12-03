using MyWorkstation.Agent.Core.Models;

namespace MyWorkstation.Agent.Core.Abstractions;

public enum DetectionState { Installed, NotInstalled, Unknown }

public sealed record DetectionResult(DetectionState State, string? Detail = null);

public enum InstallOutcome { Succeeded, AlreadyInstalled, SucceededRebootRequired, Failed, Cancelled }

public sealed record InstallResult(
    InstallOutcome Outcome,
    int? ExitCode,
    string? ErrorCode,
    string? Message,
    bool Retryable,
    bool Transient = false)
{
    /// <summary>Transient errors (network, another installer running) are retried automatically once; other retryable errors need the user.</summary>
    public bool IsSuccess => Outcome is InstallOutcome.Succeeded or InstallOutcome.AlreadyInstalled or InstallOutcome.SucceededRebootRequired;
}

public sealed record InstallContext(bool PackageAgreementsAccepted, TimeSpan Timeout, Action<string> Log);

/// <summary>
/// Installer adapter contract (spec §7.5). An adapter knows how to detect, install and verify one install
/// method using ONLY data from the trusted catalog. It never receives commands from the Profile.
/// </summary>
public interface IInstallerAdapter
{
    /// <summary>Catalog install.method handled by this adapter, e.g. "winget".</summary>
    string Method { get; }
    bool CanHandle(CatalogApp app);
    Task<DetectionResult> DetectAsync(CatalogApp app, CancellationToken ct);
    Task<InstallResult> InstallAsync(CatalogApp app, InstallContext context, CancellationToken ct);
}

public interface IAdapterRegistry
{
    IInstallerAdapter? For(CatalogApp app);
}

public sealed class AdapterRegistry(IEnumerable<IInstallerAdapter> adapters) : IAdapterRegistry
{
    private readonly IReadOnlyList<IInstallerAdapter> _adapters = adapters.ToList();
    public IInstallerAdapter? For(CatalogApp app) => _adapters.FirstOrDefault(a => a.Method == app.InstallMethod && a.CanHandle(app));
}
