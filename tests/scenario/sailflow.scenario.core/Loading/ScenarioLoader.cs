using System.Text.Json;
using System.Text.Json.Serialization;
using sailflow.scenario.core.Model;

namespace sailflow.scenario.core.Loading;

public static class ScenarioLoader
{
    public static readonly JsonSerializerOptions JsonOptions = new()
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

        var schemaErrors = ScenarioSchemaValidator.Validate(package);
        if (schemaErrors.Count > 0)
            throw new InvalidOperationException("scenario schema: " + string.Join("; ", schemaErrors));

        Validate(package, dir);
        package.PackageDirectory = dir;
        package.ResolvedProcessFile = ResolveProcessFile(package, dir);
        package.ResolvedCompanionFiles = ResolveCompanionFiles(package, dir);
        package.ResolvedSnapshotFile = ResolveSnapshotFile(package, dir);
        return package;
    }

    public static ScenarioPackage LoadById(string scenariosRoot, string suite, string scenarioId)
    {
        var path = Path.Combine(scenariosRoot, suite, scenarioId, "scenario.json");
        return Load(path);
    }

    public static IReadOnlyList<string> ListScenarioIds(string scenariosRoot, string suite, IReadOnlyList<string>? tags = null)
    {
        var suiteDir = Path.Combine(scenariosRoot, suite);
        if (!Directory.Exists(suiteDir))
            return [];

        var ids = Directory.GetDirectories(suiteDir)
            .Select(d => Path.Combine(d, "scenario.json"))
            .Where(File.Exists)
            .Select(p => new DirectoryInfo(Path.GetDirectoryName(p)!).Name)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (tags is null || tags.Count == 0)
            return ids;

        var wanted = tags
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (wanted.Count == 0)
            return ids;

        return ids.Where(id =>
            {
                var pkg = LoadById(scenariosRoot, suite, id);
                return pkg.Tags.Any(t => wanted.Contains(t));
            })
            .ToList();
    }

    public static ScenarioSnapshotPayload? LoadSnapshotPayload(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("snapshot file not found", path);
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<ScenarioSnapshotPayload>(json, JsonOptions);
    }

    public static void WriteSnapshotPayload(string path, ScenarioSnapshotPayload payload)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        File.WriteAllText(path, JsonSerializer.Serialize(payload, JsonOptions));
    }

    static void Validate(ScenarioPackage package, string dir)
    {
        var folderName = new DirectoryInfo(dir).Name;
        if (!string.Equals(folderName, package.Id, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"scenario.id '{package.Id}' must match directory name '{folderName}'");

        if ((package.Steps is null || package.Steps.Count == 0) && package.Snapshot is null)
            throw new InvalidOperationException("scenario.steps required (non-empty unless snapshot resume)");
    }

    static string ResolveProcessFile(ScenarioPackage package, string dir)
        => ResolveDefinitionFile(package.Process, dir, "process");

    static List<string> ResolveCompanionFiles(ScenarioPackage package, string dir)
    {
        var files = new List<string>();
        if (package.Companions is null || package.Companions.Count == 0)
            return files;
        for (var i = 0; i < package.Companions.Count; i++)
            files.Add(ResolveDefinitionFile(package.Companions[i], dir, $"companions[{i}]"));
        return files;
    }

    static string ResolveDefinitionFile(ProcessRef spec, string dir, string label)
    {
        if (spec is null)
            throw new InvalidOperationException($"{label} required");
        var file = spec.File;
        var rel = spec.Ref;
        if (!string.IsNullOrWhiteSpace(file) && !string.IsNullOrWhiteSpace(rel))
            throw new InvalidOperationException($"{label}.file and {label}.ref are mutually exclusive");
        if (string.IsNullOrWhiteSpace(file) && string.IsNullOrWhiteSpace(rel))
            throw new InvalidOperationException($"{label}.file or {label}.ref required");

        var relative = !string.IsNullOrWhiteSpace(file) ? file! : rel!;
        var full = Path.GetFullPath(Path.Combine(dir, relative));
        if (!File.Exists(full))
            throw new FileNotFoundException($"{label} definition file not found", full);
        return full;
    }

    static string? ResolveSnapshotFile(ScenarioPackage package, string dir)
    {
        if (package.Snapshot is null)
            return null;
        var file = package.Snapshot.File;
        var rel = package.Snapshot.Ref;
        if (string.IsNullOrWhiteSpace(file) && string.IsNullOrWhiteSpace(rel))
            return null;
        if (!string.IsNullOrWhiteSpace(file) && !string.IsNullOrWhiteSpace(rel))
            throw new InvalidOperationException("snapshot.file and snapshot.ref are mutually exclusive");
        var relative = !string.IsNullOrWhiteSpace(file) ? file! : rel!;
        var full = Path.GetFullPath(Path.Combine(dir, relative));
        if (!File.Exists(full))
            throw new FileNotFoundException("snapshot file not found", full);
        return full;
    }
}
