using MyWorkstation.Agent.Core.Prerequisites;

namespace MyWorkstation.Agent.Infrastructure;

/// <summary>Headless entry used by `MyWorkstation.Agent.exe --check|--install-prereqs` and `mw-agent prereqs`.</summary>
public static class PrereqCli
{
    public static async Task<int> RunAsync(AgentArgs args, TextWriter output, CancellationToken ct)
    {
        switch (args.Mode)
        {
            case AgentMode.Help: output.WriteLine(AgentArgs.Usage); return 0;
            case AgentMode.Invalid: output.WriteLine(args.Error); output.WriteLine(AgentArgs.Usage); return 2;
        }
        var svc = new PrereqService();
        var checkOnly = args.Mode == AgentMode.Check;
        IProgress<PrereqProgress>? progress = args.Quiet ? null : new Progress<PrereqProgress>(p => output.WriteLine($"[{p.Stage}] {p.Detail}"));
        var result = await svc.RunAsync(new PrereqOptions(checkOnly, !args.NoFallback), progress, ct);
        output.WriteLine($"{result.Status}: {result.Message}");
        output.WriteLine($"Nhật ký: {svc.LogPath}");
        output.WriteLine($"Kết quả (JSON): {svc.ResultPath}");
        return result.ExitCode;
    }
}
