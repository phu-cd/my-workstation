using MyWorkstation.Agent.Core.Abstractions;
using MyWorkstation.Agent.Core.Catalog;
using MyWorkstation.Agent.Core.Engine;
using MyWorkstation.Agent.Core.Logging;
using MyWorkstation.Agent.Core.Planning;
using MyWorkstation.Agent.Core.Reporting;
using MyWorkstation.Agent.Core.Tasks;
using MyWorkstation.Agent.Installers;

namespace MyWorkstation.Agent.Infrastructure;

/// <summary>Composition root shared by the WinForms app and the CLI.</summary>
public sealed class AgentHost
{
    public string DataRoot { get; }
    public CatalogResolver Catalog { get; }
    public IProcessRunner Runner { get; }
    public IAdapterRegistry Adapters { get; }
    public ISystemInspector Inspector { get; }
    public IRunStateStore Store { get; }
    public TaskManager Tasks { get; }
    public InstallationPlanner Planner { get; }

    private string _wingetExe = "winget";
    /// <summary>Executable used for winget. After the prerequisite phase this is the verified full path.</summary>
    public string WinGetExe => _wingetExe;
    public void UseWinGet(string? path) { if (!string.IsNullOrWhiteSpace(path)) _wingetExe = path; }

    public AgentHost(string? dataRoot = null, IProcessRunner? runner = null)
    {
        DataRoot = dataRoot ?? DefaultDataRoot();
        Catalog = CatalogResolver.LoadEmbedded();
        Runner = runner ?? new ProcessRunner();
        Adapters = new AdapterRegistry([new WinGetAdapter(Runner, () => _wingetExe)]);
        Inspector = new SystemInspector(Runner, () => _wingetExe);
        Store = new FileRunStateStore(DataRoot);
        Tasks = new TaskManager(Store, new SystemClock());
        Planner = new InstallationPlanner(Catalog, Adapters);
    }

    public static string DefaultDataRoot() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "MyWorkstation");

    public FileRunLogger LoggerFor(RunRecord run) => new(Path.Combine(Store.RunDirectory(run.RunId), "agent.log"));

    public InstallationEngine EngineFor(IRunLogger log, EngineOptions? opt = null) => new(Catalog, Adapters, Tasks, log, opt);

    public string WriteReport(RunRecord run)
    {
        var dir = Store.RunDirectory(run.RunId);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "report.txt");
        File.WriteAllText(path, RunReport.ToText(run));
        return path;
    }
}
