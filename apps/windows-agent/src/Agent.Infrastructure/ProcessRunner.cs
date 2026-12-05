using System.Diagnostics;
using System.Text;
using MyWorkstation.Agent.Core.Abstractions;

namespace MyWorkstation.Agent.Infrastructure;

/// <summary>Starts a process WITHOUT a shell, with an explicit argument list, a timeout and output capture.</summary>
public sealed class ProcessRunner : IProcessRunner
{
    public Task<ProcessResult> RunAsync(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken ct) =>
        RunWithEnvAsync(fileName, arguments, timeout, ct, null);

    /// <summary>Same as RunAsync, plus extra environment variables for the child (used to hand paths to fixed PowerShell scripts without string-building them into code).</summary>
    public async Task<ProcessResult> RunWithEnvAsync(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken ct, IReadOnlyDictionary<string, string>? environment)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var a in arguments) psi.ArgumentList.Add(a);
        if (environment is not null) foreach (var (k, v) in environment) psi.Environment[k] = v;

        using var p = new Process { StartInfo = psi };
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();
        p.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (stdout) stdout.AppendLine(e.Data); };
        p.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (stderr) stderr.AppendLine(e.Data); };
        try { p.Start(); }
        catch (System.ComponentModel.Win32Exception ex)
        {
            return new ProcessResult(-1, "", $"Không chạy được '{fileName}': {ex.Message}", TimedOut: false);
        }
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();

        using var timeoutCts = new CancellationTokenSource(timeout);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);
        try
        {
            await p.WaitForExitAsync(linked.Token);
        }
        catch (OperationCanceledException)
        {
            try { p.Kill(entireProcessTree: true); } catch { /* already exited */ }
            return new ProcessResult(-1, stdout.ToString(), stderr.ToString(), TimedOut: timeoutCts.IsCancellationRequested, Cancelled: ct.IsCancellationRequested);
        }
        p.WaitForExit(); // flush async output
        return new ProcessResult(p.ExitCode, stdout.ToString(), stderr.ToString(), TimedOut: false);
    }
}
