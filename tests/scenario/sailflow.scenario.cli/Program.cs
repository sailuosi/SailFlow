using System.Collections.Concurrent;
using sailflow.scenario.bizhooks;
using sailflow.scenario.core.Abstractions;
using sailflow.scenario.core.Loading;
using sailflow.scenario.core.Model;
using sailflow.scenario.core.Pipeline;
using sailflow.scenario.core.Reporting;
using sailflow.scenario.engine;
using sailflow.scenario.oahost;

static int Usage()
{
    Console.WriteLine("""
        Usage:
          run --suite engine|bizhooks|oahost --scenario <id> [options]
          run --suite engine|bizhooks|oahost --all [--tag <t>] [--parallel [n]] [options]
          run --all-suites [--tag <t>] [--parallel [n]] [options]
          validate --suite engine|bizhooks|oahost [--all|--scenario <id>]
          validate --all-suites

        Options:
          --db <path>              覆盖默认库
          --keep                   保留流程实例
          --report <json>          写出最后一次结果 JSON
          --tag <t>                可重复；场景 tags 命中任一即选中
          --parallel [n]           并行跑场景（各 worker 独立库文件；默认度=CPU）
          --instance <piId>        附着已有实例（中途起跑）
          --from-step <stepId>     从该 step.id 起执行
          --write-snapshot <path>  跑完写出快照 JSON（配合 --keep）
          --mode auto|manual       默认 auto；manual 每步 stdin 确认
          --include-experimental   --all 时包含 experimental 场景

        Defaults:
          scenarios: <repo>/tests/scenario/scenarios
          db: .runs/scenario.db | .runs/bizhooks.db | .runs/oahost.db
        """);
    return 2;
}

if (args.Length == 0)
    return Usage();

var cmd = args[0];
if (string.Equals(cmd, "validate", StringComparison.OrdinalIgnoreCase))
    return await ValidateMain(args.AsSpan(1).ToArray());
if (!string.Equals(cmd, "run", StringComparison.OrdinalIgnoreCase))
    return Usage();

string? suite = null;
string? scenarioId = null;
var all = false;
var allSuites = false;
var keep = false;
string? dbPath = null;
string? reportPath = null;
var tags = new List<string>();
int? parallel = null;
string? attachInstance = null;
string? fromStep = null;
string? writeSnapshot = null;
var mode = RunMode.Auto;
var includeExperimental = false;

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
        case "--tag":
            var t = Next();
            if (!string.IsNullOrWhiteSpace(t)) tags.Add(t!);
            break;
        case "--parallel":
            parallel = 0; // 0 = default CPU
            if (i + 1 < args.Length && int.TryParse(args[i + 1], out var n) && n > 0)
            {
                parallel = n;
                i++;
            }
            break;
        case "--instance": attachInstance = Next(); break;
        case "--from-step": fromStep = Next(); break;
        case "--write-snapshot": writeSnapshot = Next(); break;
        case "--mode":
            var m = Next();
            mode = string.Equals(m, "manual", StringComparison.OrdinalIgnoreCase)
                ? RunMode.Manual
                : RunMode.Auto;
            break;
        case "--include-experimental": includeExperimental = true; break;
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
var suites = allSuites ? new[] { "engine", "bizhooks", "oahost" } : new[] { suite! };

var exit = 0;
ScenarioRunResult? last = null;
Func<ScenarioStep, Task<StepOverrides?>>? manual = null;
if (mode == RunMode.Manual)
{
    manual = step =>
    {
        Console.WriteLine($"  [manual] step={step.Id ?? "-"} verb={step.Verb} actor={step.Actor}  Enter=continue / s=skip args");
        var line = Console.ReadLine();
        if (string.Equals(line, "s", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult<StepOverrides?>(new StepOverrides());
        return Task.FromResult<StepOverrides?>(null);
    };
}

foreach (var s in suites)
{
    var ids = allSuites || all
        ? ScenarioLoader.ListScenarioIds(scenariosRoot, s, tags)
        : [scenarioId!];

    if ((allSuites || all) && !includeExperimental)
    {
        ids = ids.Where(id =>
            {
                var pkg = ScenarioLoader.LoadById(scenariosRoot, s, id);
                return !pkg.Experimental;
            })
            .ToList();
    }

    if (ids.Count == 0)
    {
        Console.Error.WriteLine($"No scenarios under {Path.Combine(scenariosRoot, s)}"
                                + (tags.Count > 0 ? $" tags=[{string.Join(",", tags)}]" : ""));
        return 2;
    }

    var degree = parallel is null
        ? 1
        : parallel.Value <= 0 ? Math.Max(1, Environment.ProcessorCount) : parallel.Value;

    Console.WriteLine($"=== suite {s} ({ids.Count}) parallel={degree} ===");

    if (degree <= 1)
    {
        var (host, assertor) = CreateSuite(s);
        var runner = new ScenarioRunner(host, assertor);
        var suiteDb = ResolveDbPath(scenarioRoot, s, allSuites ? null : dbPath);
        foreach (var id in ids)
        {
            var package = ScenarioLoader.LoadById(scenariosRoot, s, id);
            last = await runner.RunAsync(package, BuildOptions(suiteDb, keep, attachInstance, fromStep, writeSnapshot, mode, manual));
            ReportWriter.WriteConsole(last);
            if (!string.IsNullOrWhiteSpace(last.WorkbenchHint))
                Console.WriteLine($"  hint: {last.WorkbenchHint}");
            var code = ReportWriter.ToExitCode(last);
            if (code != 0)
                exit = code;
        }
    }
    else
    {
        var bag = new ConcurrentBag<(string Id, ScenarioRunResult Result)>();
        await Parallel.ForEachAsync(
            ids.Select((id, idx) => (id, idx)),
            new ParallelOptions { MaxDegreeOfParallelism = degree },
            async (item, _) =>
            {
                var (host, assertor) = CreateSuite(s);
                var runner = new ScenarioRunner(host, assertor);
                var workerDb = ResolveParallelDbPath(scenarioRoot, s, item.idx);
                var package = ScenarioLoader.LoadById(scenariosRoot, s, item.id);
                var result = await runner.RunAsync(
                    package,
                    BuildOptions(workerDb, keep, attachInstance, fromStep, writeSnapshot, RunMode.Auto, null));
                bag.Add((item.id, result));
            });

        foreach (var row in bag.OrderBy(x => x.Id, StringComparer.OrdinalIgnoreCase))
        {
            last = row.Result;
            ReportWriter.WriteConsole(last);
            if (!string.IsNullOrWhiteSpace(last.WorkbenchHint))
                Console.WriteLine($"  hint: {last.WorkbenchHint}");
            var code = ReportWriter.ToExitCode(last);
            if (code != 0)
                exit = code;
        }
    }
}

if (!string.IsNullOrWhiteSpace(reportPath) && last is not null)
    ReportWriter.WriteJson(last, reportPath);

return exit;

static async Task<int> ValidateMain(string[] args)
{
    string? suite = null;
    string? scenarioId = null;
    var all = false;
    var allSuites = false;
    for (var i = 0; i < args.Length; i++)
    {
        string? Next() => i + 1 < args.Length ? args[++i] : null;
        switch (args[i])
        {
            case "--suite": suite = Next(); break;
            case "--scenario":
            case "--id": scenarioId = Next(); break;
            case "--all": all = true; break;
            case "--all-suites": allSuites = true; break;
            default:
                Console.Error.WriteLine($"Unknown arg: {args[i]}");
                return Usage();
        }
    }

    if (allSuites)
        suite = null;
    else
    {
        suite ??= "engine";
        if (!all && string.IsNullOrWhiteSpace(scenarioId))
            return Usage();
    }

    var scenarioRoot = FindScenarioRoot();
    var scenariosRoot = Path.Combine(scenarioRoot, "scenarios");
    var suites = allSuites ? new[] { "engine", "bizhooks", "oahost" } : new[] { suite! };
    var exit = 0;
    foreach (var s in suites)
    {
        var ids = allSuites || all
            ? ScenarioLoader.ListScenarioIds(scenariosRoot, s)
            : [scenarioId!];
        foreach (var id in ids)
        {
            try
            {
                var pkg = ScenarioLoader.LoadById(scenariosRoot, s, id);
                var errs = ScenarioSchemaValidator.Validate(pkg);
                if (errs.Count > 0)
                {
                    Console.WriteLine($"[INVALID] {s}/{id}: {string.Join("; ", errs)}");
                    exit = 2;
                }
                else
                    Console.WriteLine($"[OK] {s}/{id}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[INVALID] {s}/{id}: {ex.Message}");
                exit = 2;
            }
        }
    }

    await Task.CompletedTask;
    return exit;
}

static RunOptions BuildOptions(
    string suiteDb,
    bool keep,
    string? attachInstance,
    string? fromStep,
    string? writeSnapshot,
    RunMode mode,
    Func<ScenarioStep, Task<StepOverrides?>>? manual)
    => new()
    {
        Mode = mode,
        Keep = keep,
        DbPath = suiteDb,
        AttachProcessInstanceId = attachInstance,
        FromStep = fromStep,
        WriteSnapshotPath = writeSnapshot,
        ManualContinue = manual
    };

static (IScenarioHost Host, IScenarioAssertor Assertor) CreateSuite(string suite)
{
    if (string.Equals(suite, "engine", StringComparison.OrdinalIgnoreCase))
        return (new EngineScenarioHost(), new EngineTableAssertor());

    if (string.Equals(suite, "bizhooks", StringComparison.OrdinalIgnoreCase))
    {
        var (host, assertor, _) = BizHooksHostFactory.Create();
        return (host, assertor);
    }

    if (string.Equals(suite, "oahost", StringComparison.OrdinalIgnoreCase))
    {
        var (host, assertor) = OaHostHostFactory.Create();
        return (host, assertor);
    }

    throw new InvalidOperationException($"Unknown suite '{suite}'. Use engine, bizhooks or oahost.");
}

static string ResolveDbPath(string scenarioRoot, string suite, string? explicitDb)
{
    if (!string.IsNullOrWhiteSpace(explicitDb))
        return explicitDb!;
    var file = suite.ToLowerInvariant() switch
    {
        "bizhooks" => "bizhooks.db",
        "oahost" => "oahost.db",
        _ => "scenario.db"
    };
    return Path.Combine(scenarioRoot, ".runs", file);
}

static string ResolveParallelDbPath(string scenarioRoot, string suite, int workerIndex)
{
    var name = suite.ToLowerInvariant() switch
    {
        "bizhooks" => "bizhooks",
        "oahost" => "oahost",
        _ => "scenario"
    };
    return Path.Combine(scenarioRoot, ".runs", "parallel", $"{name}-w{workerIndex}.db");
}

static string FindScenarioRoot()
{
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
