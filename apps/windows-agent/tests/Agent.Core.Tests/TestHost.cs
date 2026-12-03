using MyWorkstation.Agent.Core.Abstractions;
using MyWorkstation.Agent.Core.Catalog;
using MyWorkstation.Agent.Core.Engine;
using MyWorkstation.Agent.Core.Logging;
using MyWorkstation.Agent.Core.Models;
using MyWorkstation.Agent.Core.Planning;
using MyWorkstation.Agent.Core.Profiles;
using MyWorkstation.Agent.Core.Tasks;
using MyWorkstation.Agent.Installers;

namespace MyWorkstation.Agent.Tests;

public sealed class TestHost
{
    public FakeWinGet WinGet { get; } = new();
    public CatalogResolver Catalog { get; } = CatalogResolver.LoadEmbedded();
    public IAdapterRegistry Adapters { get; }
    public IRunStateStore Store { get; }
    public TaskManager Tasks { get; }
    public InstallationPlanner Planner { get; }
    public MemoryRunLogger Log { get; } = new();

    public TestHost(IRunStateStore? store = null)
    {
        Adapters = new AdapterRegistry([new WinGetAdapter(WinGet)]);
        Store = store ?? new InMemoryRunStateStore();
        Tasks = new TaskManager(Store, new FixedClock());
        Planner = new InstallationPlanner(Catalog, Adapters);
    }

    public InstallationEngine Engine(int autoRetries = 1) =>
        new(Catalog, Adapters, Tasks, Log, new EngineOptions { AutoRetries = autoRetries, AutoRetryDelay = TimeSpan.Zero, TaskTimeout = TimeSpan.FromSeconds(5) });

    public static Profile Profile(params string[] appIds) =>
        ProfileLoader.LoadText(ProfileJson(appIds)).Profile ?? throw new InvalidOperationException("bad test profile");

    public static string ProfileJson(params string[] appIds)
    {
        var items = string.Join(",", appIds.Select(id => $"{{\"appId\":\"{id}\",\"resourceType\":\"{Rt(id)}\",\"selected\":true,\"install\":{(Rt(id) is "desktop_app" or "system_utility" ? "true" : "false")}}}"));
        return $"{{\"schemaVersion\":\"1.0\",\"profileId\":\"test-profile\",\"name\":\"Test\",\"createdAt\":\"2026-12-03T10:00:00Z\",\"updatedAt\":\"2026-12-03T10:00:00Z\",\"platform\":{{\"os\":\"windows\",\"architecture\":[\"x64\"]}},\"items\":[{items}]}}";
    }

    private static readonly CatalogResolver Cat = CatalogResolver.LoadEmbedded();
    private static string Rt(string id) => Cat.Resolve(id)?.ResourceType ?? "desktop_app";

    public async Task<(InstallationPlan Plan, RunRecord Run)> PlanAndCreateRun(SystemInfo sys, params string[] appIds)
    {
        var plan = await Planner.CreatePlanAsync(Profile(appIds), sys, CancellationToken.None);
        var run = Tasks.CreateRun(plan, "/tmp/p.json", "hash", agreementsAccepted: true);
        return (plan, run);
    }
}
