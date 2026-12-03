namespace MyWorkstation.Agent.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => MessageBox.Show($"Lỗi không mong muốn: {e.Exception.Message}", "My Workstation Agent", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new MainForm(args.FirstOrDefault(a => a.EndsWith(".json", StringComparison.OrdinalIgnoreCase))));
    }
}
