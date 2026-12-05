using System.Runtime.InteropServices;
using MyWorkstation.Agent.Core.Prerequisites;
using MyWorkstation.Agent.Infrastructure;

namespace MyWorkstation.Agent.App;

internal static class Program
{
    [DllImport("kernel32.dll")] private static extern bool AttachConsole(int dwProcessId);
    private const int AttachParentProcess = -1;

    [STAThread]
    private static int Main(string[] args)
    {
        var parsed = AgentArgs.Parse(args);
        if (parsed.IsHeadless)
        {
            // The exe is a GUI-subsystem program: attach to the parent console so `--check` prints in PowerShell/cmd.
            AttachConsole(AttachParentProcess);
            var stdout = new StreamWriter(Console.OpenStandardOutput(), new System.Text.UTF8Encoding(false)) { AutoFlush = true };
            return PrereqCli.RunAsync(parsed, stdout, CancellationToken.None).GetAwaiter().GetResult();
        }
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => MessageBox.Show($"Lỗi không mong muốn: {e.Exception.Message}", "My Workstation Agent", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm(parsed.ProfilePath));
        return 0;
    }
}
