using System.Text.Json;
using System.Text.Json.Serialization;
using sailflow.scenario.core.Model;

namespace sailflow.scenario.core.Loading;

public static class ScenarioLoader
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static ScenarioPackage Load(string scenarioJsonPath)
    {
        if (!File.Exists(scenarioJsonPath))
            throw new FileNotFoundException("scenario.json not found", scenarioJsonPath);

        var dir = Path.GetDirectoryName(Path.GetFullPath(scenarioJsonPath))
                  ?? throw new InvalidOperationException("scenario directory missing");
        var json = File.ReadAllText(scenarioJsonPath);
        var package = JsonSerializer.Deserialize<ScenarioPackage>(json, JsonOptions)
                      ?? throw new InvalidOperationException("scenario.json deserialize returned null");

        Validate(package, dir);
        package.PackageDirectory = dir;
        package.ResolvedProcessFile = ResolveProcessFile(package, dir);
        return package;
    }

    public static ScenarioPackage LoadById(string scenariosRoot, string suite, string scenarioId)
    {
        var path = Path.Combine(scenariosRoot, suite, scenarioId, "scenario.json");
        return Load(path);
    }

    public static IReadOnlyList<string> ListScenarioIds(string scenariosRoot, string suite)
    {
        var suiteDir = Path.Combine(scenariosRoot, suite);
        if (!Directory.Exists(suiteDir))
            return [];

        return Directory.GetDirectories(suiteDir)
            .Select(d => Path.Combine(d, "scenario.json"))
            .Where(File.Exists)
            .Select(p => new DirectoryInfo(Path.GetDirectoryName(p)!).Name)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    static void Validate(ScenarioPackage package, string dir)
    {
        if (string.IsNullOrWhiteSpace(package.Id))
            throw new InvalidOperationException("scenario.id required");
        if (string.IsNullOrWhiteSpace(package.Suite))
            throw new InvalidOperationException("scenario.suite required");
        if (string.IsNullOrWhiteSpace(package.Title))
            throw new InvalidOperationException("scenario.title required");
        if (package.Process is null)
            throw new InvalidOperationException("scenario.process required");
        if (package.Expect is null)
            throw new InvalidOperationException("scenario.expect required");
        if (package.Steps is null || package.Steps.Count == 0)
            throw new InvalidOperationException("scenario.steps required (non-empty for skeleton)");

        var folderName = new DirectoryInfo(dir).Name;
        if (!string.Equals(folderName, package.Id, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"scenario.id '{package.Id}' must match directory name '{folderName}'");
    }

    static string ResolveProcessFile(ScenarioPackage package, string dir)
    {
        var file = package.Process.File;
        var rel = package.Process.Ref;
        if (!string.IsNullOrWhiteSpace(file) && !string.IsNullOrWhiteSpace(rel))
            throw new InvalidOperationException("process.file and process.ref are mutually exclusive");
        if (string.IsNullOrWhiteSpace(file) && string.IsNullOrWhiteSpace(rel))
            throw new InvalidOperationException("process.file or process.ref required");

        var relative = !string.IsNullOrWhiteSpace(file) ? file! : rel!;
        var full = Path.GetFullPath(Path.Combine(dir, relative));
        if (!File.Exists(full))
            throw new FileNotFoundException("process definition file not found", full);
        return full;
    }
}
