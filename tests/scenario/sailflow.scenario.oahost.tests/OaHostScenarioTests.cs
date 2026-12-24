using sailflow.scenario.core.Loading;
using sailflow.scenario.core.Pipeline;
using sailflow.scenario.oahost;
using Xunit;

namespace sailflow.scenario.oahost.tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class OaHostSuiteCollection : ICollectionFixture<OaHostSuiteFixture>
{
    public const string Name = "oahost-suite";
}

public sealed class OaHostSuiteFixture
{
    readonly object _gate = new();
    ScenarioRunner? _runner;

    public ScenarioRunner Runner
    {
        get
        {
            lock (_gate)
            {
                if (_runner is not null)
                    return _runner;
                var (host, assertor) = OaHostHostFactory.Create();
                _runner = new ScenarioRunner(host, assertor);
                return _runner;
            }
        }
    }

    public static IEnumerable<object[]> ListIds()
        => ScenarioLoader.ListScenarioIds(ScenarioPaths.ScenariosRoot, "oahost")
            .Where(id =>
            {
                var pkg = ScenarioLoader.LoadById(ScenarioPaths.ScenariosRoot, "oahost", id);
                return !pkg.Experimental;
            })
            .Select(id => new object[] { id });

    public async Task RunAsync(string scenarioId)
    {
        var package = ScenarioLoader.LoadById(ScenarioPaths.ScenariosRoot, "oahost", scenarioId);
        Directory.CreateDirectory(ScenarioPaths.RunsRoot);
        var result = await Runner.RunAsync(package, new RunOptions
        {
            Mode = RunMode.Auto,
            Keep = false,
            DbPath = Path.Combine(ScenarioPaths.RunsRoot, "oahost.db")
        });

        if (!string.Equals(result.Result, "passed", StringComparison.OrdinalIgnoreCase))
        {
            var detail = result.Failures.Count == 0
                ? $"{result.Phase}: {result.Message}"
                : string.Join("; ", result.Failures.Select(f =>
                    $"{f.Path}: expected={f.Expected} actual={f.Actual}"));
            Assert.Fail($"oahost/{scenarioId} {result.Result}: {detail}");
        }
    }
}

static class ScenarioPaths
{
    public static string ScenarioRoot { get; } = FindScenarioRoot();
    public static string ScenariosRoot => Path.Combine(ScenarioRoot, "scenarios");
    public static string RunsRoot => Path.Combine(ScenarioRoot, ".runs");

    static string FindScenarioRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 12 && dir is not null; i++, dir = dir.Parent)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "scenarios"))
                && (File.Exists(Path.Combine(dir.FullName, "sailflow.scenario.slnx"))
                    || Directory.Exists(Path.Combine(dir.FullName, "sailflow.scenario.cli"))))
                return dir.FullName;

            var nested = Path.Combine(dir.FullName, "scenario");
            if (Directory.Exists(Path.Combine(nested, "scenarios")))
                return nested;

            var underTests = Path.Combine(dir.FullName, "tests", "scenario");
            if (Directory.Exists(Path.Combine(underTests, "scenarios")))
                return underTests;
        }

        throw new InvalidOperationException(
            "Cannot locate tests/scenario root from test BaseDirectory.");
    }
}

[Collection(OaHostSuiteCollection.Name)]
public sealed class OaHostScenarioTests
{
    readonly OaHostSuiteFixture _fx;

    public OaHostScenarioTests(OaHostSuiteFixture fx) => _fx = fx;

    public static IEnumerable<object[]> Cases() => OaHostSuiteFixture.ListIds();

    [Theory]
    [MemberData(nameof(Cases))]
    [Trait("Suite", "OaHost")]
    public Task Scenario_passes(string scenarioId)
        => _fx.RunAsync(scenarioId);
}
