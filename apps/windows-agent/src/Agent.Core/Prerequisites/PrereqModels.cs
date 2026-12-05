using System.Text.Json.Serialization;

namespace MyWorkstation.Agent.Core.Prerequisites;

/// <summary>Result of running "winget --version" (or locating the binary).</summary>
public sealed record WinGetProbe(bool Working, string? Version, string? Path, string? Detail)
{
    public static WinGetProbe NotFound(string? detail = null) => new(false, null, null, detail);
}

/// <summary>Everything the planner needs to know about the machine. Gathered by IPrereqEnvironment, decided by PrereqPlanner (pure).</summary>
public sealed record PrereqFacts(
    bool IsWindows,
    int OsBuild,
    string Architecture,            // "x64" | "arm64" | "x86" | ...
    bool IsElevated,
    string? EditionId,              // HKLM\...\CurrentVersion\EditionID, e.g. "Professional", "EnterpriseS"
    bool AppxServiceAvailable,
    bool InternetAvailable,
    long FreeTempBytes,
    WinGetProbe WinGet,
    string? AppInstallerPackageVersion)   // Microsoft.DesktopAppInstaller registered for this user (even if winget does not run)
{
    public bool IsLtscOrServer => EditionId is { } e && (e.Contains("EnterpriseS", StringComparison.OrdinalIgnoreCase) || e.Contains("Server", StringComparison.OrdinalIgnoreCase) || e.Contains("IoT", StringComparison.OrdinalIgnoreCase));
}

public enum IssueSeverity { Info, Warning, Blocker }

public sealed record PrereqIssue(string Code, IssueSeverity Severity, string Message);

public enum PrereqOutcome { Ready, NeedsInstall, Blocked }

public sealed record PrereqPlan(PrereqOutcome Outcome, IReadOnlyList<PrereqIssue> Issues, bool TryRegisterExisting)
{
    public IEnumerable<PrereqIssue> Blockers => Issues.Where(i => i.Severity == IssueSeverity.Blocker);
}

public sealed record PrereqOptions(bool CheckOnly = false, bool AllowFallback = true);

[JsonConverter(typeof(JsonStringEnumConverter<PrereqStatus>))]
public enum PrereqStatus { Ready, NeedsInstall, Blocked, Installed, Failed, Cancelled }

public sealed record PrereqResult(
    PrereqStatus Status,
    string Message,
    IReadOnlyList<PrereqIssue> Issues,
    string? WinGetVersion = null,
    string? WinGetPath = null,
    string? FailureCode = null,
    bool NeedsElevation = false,
    bool Retryable = false)
{
    public bool IsSuccess => Status is PrereqStatus.Ready or PrereqStatus.Installed;

    /// <summary>Process exit code for the CLI mode (documented in docs/PREREQUISITES.md).</summary>
    public int ExitCode => Status switch
    {
        PrereqStatus.Ready or PrereqStatus.Installed => 0,
        PrereqStatus.NeedsInstall => 10,
        PrereqStatus.Blocked => 3,
        PrereqStatus.Cancelled => 5,
        _ => NeedsElevation ? 4 : 1,
    };
}

public sealed record PrereqProgress(string Stage, string Detail, double? Fraction);
