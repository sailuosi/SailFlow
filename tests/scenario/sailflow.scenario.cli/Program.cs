using sailflow.scenario.core.Loading;
using sailflow.scenario.core.Pipeline;
using sailflow.scenario.core.Reporting;
using sailflow.scenario.engine;

static int Usage()
{
    Console.WriteLine("""
        Usage:
          run --suite engine --scenario <id> [--db <path>] [--keep] [--report <json>]
          run --suite engine --all [--db <path>] [--keep] [--report <json>]

        Defaults:
          scenarios root: <repo>/tests/scenario/scenarios
          db: <repo>/tests/scenario/.runs/scenario.db
        """);
    return 2;
}

if (args.Length == 0 || !string.Equals(args[0], "run", StringComparison.OrdinalIgnoreCase))
    return Usage();

string? suite = null;
string? scenarioId = null;
var all = false;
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
        case "--keep": keep = true; break;
        case "--db": dbPath = Next(); break;
        case "--report": reportPath = Next(); break;
        default:
            Console.Error.WriteLine($"Unknown arg: {a}");
            return Usage();
    }
}

suite ??= "engine";
if (!all && string.IsNullOrWhiteSpace(scenarioId))
    return Usage();

var scenarioRoot = FindScenarioRoot();
var scenariosRoot = Path.Combine(scenarioRoot, "scenarios");
dbPath ??= Path.Combine(scenarioRoot, ".runs", "scenario.db");

var host = new EngineScenarioHost();
var assertor = new EngineTableAssertor();
var runner = new ScenarioRunner(host, assertor);
var options = new RunOptions
{
    Mode = RunMode.Auto,
    Keep = keep,
    DbPath = dbPath
};

var ids = all
    ? ScenarioLoader.ListScenarioIds(scenariosRoot, suite)
    : [scenarioId!];

if (ids.Count == 0)
{
    Console.Error.WriteLine($"No scenarios under {Path.Combine(scenariosRoot, suite)}");
    return 2;
}

var exit = 0;
ScenarioRunResult? last = null;
foreach (var id in ids)
{
    var package = ScenarioLoader.LoadById(scenariosRoot, suite, id);
    if (!string.Equals(package.Suite, suite, StringComparison.OrdinalIgnoreCase))
    {
        Console.Error.WriteLine($"suite mismatch: package={package.Suite} cli={suite}");
        return 2;
    }

    last = await runner.RunAsync(package, options);
    ReportWriter.WriteConsole(last);
    var code = ReportWriter.ToExitCode(last);
    if (code != 0)
        exit = code;
}

if (!string.IsNullOrWhiteSpace(reportPath) && last is not null)
    ReportWriter.WriteJson(last, reportPath);

return exit;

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
