using sailflow.scenario.bizhooks;
using sailflow.scenario.core.Abstractions;
using sailflow.scenario.core.Loading;
using sailflow.scenario.core.Pipeline;
using sailflow.scenario.core.Reporting;
using sailflow.scenario.engine;

static int Usage()
{
    Console.WriteLine("""
        Usage:
          run --suite engine|bizhooks --scenario <id> [--db <path>] [--keep] [--report <json>]
          run --suite engine|bizhooks --all [--db <path>] [--keep] [--report <json>]
          run --all-suites [--keep] [--report <json>]

        Defaults:
          scenarios root: <repo>/tests/scenario/scenarios
          db: <repo>/tests/scenario/.runs/scenario.db
               (bizhooks → .runs/bizhooks.db；--all-suites 各套件各一库)
        """);
    return 2;
}

if (args.Length == 0 || !string.Equals(args[0], "run", StringComparison.OrdinalIgnoreCase))
    return Usage();

string? suite = null;
string? scenarioId = null;
var all = false;
var allSuites = false;
var keep = false;
string? dbPath = null;
string? reportPath = null;

for (var i = 1; i < args.Length; i++)
{
    var a = args[i];
    string? Next() => i + 1 < args.Length ? args[++i] : null;
    switch (a)
    {
        case "--suite": suite = Next(); break;
        case "--scenario":
        case "--id": scenarioId = Next(); break;
        case "--all": all = true; break;
        case "--all-suites": allSuites = true; break;
        case "--keep": keep = true; break;
        case "--db": dbPath = Next(); break;
        case "--report": reportPath = Next(); break;
        default:
            Console.Error.WriteLine($"Unknown arg: {a}");
            return Usage();
    }
}

if (allSuites)
{
    if (!string.IsNullOrWhiteSpace(suite) || !string.IsNullOrWhiteSpace(scenarioId) || all)
        return Usage();
}
else
{
    suite ??= "engine";
    if (!all && string.IsNullOrWhiteSpace(scenarioId))
        return Usage();
}

var scenarioRoot = FindScenarioRoot();
var scenariosRoot = Path.Combine(scenarioRoot, "scenarios");

var suites = allSuites
    ? new[] { "engine", "bizhooks" }
    : [suite!];

var exit = 0;
ScenarioRunResult? last = null;

foreach (var s in suites)
{
    var (host, assertor) = CreateSuite(s);
    var runner = new ScenarioRunner(host, assertor);
    var suiteDb = ResolveDbPath(scenarioRoot, s, allSuites ? null : dbPath);
    var options = new RunOptions
    {
        Mode = RunMode.Auto,
        Keep = keep,
        DbPath = suiteDb
    };

    var ids = allSuites || all
        ? ScenarioLoader.ListScenarioIds(scenariosRoot, s)
        : [scenarioId!];

    if (ids.Count == 0)
    {
        Console.Error.WriteLine($"No scenarios under {Path.Combine(scenariosRoot, s)}");
        return 2;
    }

    Console.WriteLine($"=== suite {s} ({ids.Count}) db={suiteDb} ===");
    foreach (var id in ids)
    {
        var package = ScenarioLoader.LoadById(scenariosRoot, s, id);
        if (!string.Equals(package.Suite, s, StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine($"suite mismatch: package={package.Suite} cli={s}");
            return 2;
        }

        last = await runner.RunAsync(package, options);
        ReportWriter.WriteConsole(last);
        var code = ReportWriter.ToExitCode(last);
        if (code != 0)
            exit = code;
    }
}

if (!string.IsNullOrWhiteSpace(reportPath) && last is not null)
    ReportWriter.WriteJson(last, reportPath);

return exit;

static (IScenarioHost Host, IScenarioAssertor Assertor) CreateSuite(string suite)
{
    if (string.Equals(suite, "engine", StringComparison.OrdinalIgnoreCase))
        return (new EngineScenarioHost(), new EngineTableAssertor());

    if (string.Equals(suite, "bizhooks", StringComparison.OrdinalIgnoreCase))
    {
        var (host, assertor, _) = BizHooksHostFactory.Create();
        return (host, assertor);
    }

    throw new InvalidOperationException($"Unknown suite '{suite}'. Use engine or bizhooks.");
}

static string ResolveDbPath(string scenarioRoot, string suite, string? explicitDb)
{
    if (!string.IsNullOrWhiteSpace(explicitDb))
        return explicitDb!;
    var file = string.Equals(suite, "bizhooks", StringComparison.OrdinalIgnoreCase)
        ? "bizhooks.db"
        : "scenario.db";
    return Path.Combine(scenarioRoot, ".runs", file);
}

static string FindScenarioRoot()
{
    // Directory that contains scenarios/ (tests/scenario)
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    for (var i = 0; i < 10 && dir is not null; i++, dir = dir.Parent)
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

    var asm = AppContext.BaseDirectory;
    dir = new DirectoryInfo(asm);
    for (var i = 0; i < 10 && dir is not null; i++, dir = dir.Parent)
    {
        if (Directory.Exists(Path.Combine(dir.FullName, "scenarios"))
            && Directory.Exists(Path.Combine(dir.FullName, "sailflow.scenario.cli")))
            return dir.FullName;
    }

    throw new InvalidOperationException("Cannot locate tests/scenario root. Run from repo or tests/scenario.");
}
