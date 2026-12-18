using sailflow.scenario.bizhooks;
using sailflow.scenario.core.Loading;
using sailflow.scenario.core.Pipeline;
using sailflow.scenario.engine;
using Xunit;

namespace sailflow.scenario.tests;

/// <summary>套件内串行：共用 SQLite Client，避免并行建库竞态。</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ScenarioSuiteCollection : ICollectionFixture<ScenarioSuiteFixture>
{
    public const string Name = "scenario-suite";
}

public sealed class ScenarioSuiteFixture
{
    readonly object _gate = new();
    ScenarioRunner? _engine;
    ScenarioRunner? _bizhooks;

    public ScenarioRunner Engine
    {
        get
        {
            lock (_gate)
            {
                return _engine ??= new ScenarioRunner(
                    new EngineScenarioHost(),
                    new EngineTableAssertor());
            }
        }
    }

    public ScenarioRunner BizHooks
    {
        get
        {
            lock (_gate)
            {
                if (_bizhooks is not null)
                    return _bizhooks;
                var (host, assertor, _) = BizHooksHostFactory.Create();
                _bizhooks = new ScenarioRunner(host, assertor);
                return _bizhooks;
            }
        }
    }

    public static IEnumerable<object[]> ListIds(string suite)
        => ScenarioLoader.ListScenarioIds(ScenarioPaths.ScenariosRoot, suite)
            .Where(id =>
            {
                var pkg = ScenarioLoader.LoadById(ScenarioPaths.ScenariosRoot, suite, id);
                return !pkg.Experimental;
            })
            .Select(id => new object[] { id });

    public async Task RunAsync(string suite, string scenarioId)
    {
        var package = ScenarioLoader.LoadById(ScenarioPaths.ScenariosRoot, suite, scenarioId);
        var dbFile = string.Equals(suite, "bizhooks", StringComparison.OrdinalIgnoreCase)
            ? "bizhooks.db"
            : "scenario.db";
        var runner = string.Equals(suite, "bizhooks", StringComparison.OrdinalIgnoreCase)
            ? BizHooks
            : Engine;

        Directory.CreateDirectory(ScenarioPaths.RunsRoot);
        var result = await runner.RunAsync(package, new RunOptions
        {
            Mode = RunMode.Auto,
            Keep = false,
            DbPath = Path.Combine(ScenarioPaths.RunsRoot, dbFile)
        });

        if (!string.Equals(result.Result, "passed", StringComparison.OrdinalIgnoreCase))
        {
            var detail = result.Failures.Count == 0
                ? $"{result.Phase}: {result.Message}"
                : string.Join("; ", result.Failures.Select(f =>
                    $"{f.Path}: expected={f.Expected} actual={f.Actual}"));
            Assert.Fail($"{suite}/{scenarioId} {result.Result}: {detail}");
        }
    }
}
