namespace MyWorkstation.Agent.Core.Abstractions;

public sealed record ProcessResult(int ExitCode, string StdOut, string StdErr, bool TimedOut, bool Cancelled = false);

/// <summary>
/// Runs a fixed executable with a fixed argument list. Implementations must NOT use a shell
/// (no cmd.exe / powershell), must pass arguments via ArgumentList, and must kill the process tree on timeout.
/// </summary>
public interface IProcessRunner
{
    Task<ProcessResult> RunAsync(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken ct);
}

public interface IClock { DateTimeOffset UtcNow { get; } }
public sealed class SystemClock : IClock { public DateTimeOffset UtcNow => DateTimeOffset.UtcNow; }
