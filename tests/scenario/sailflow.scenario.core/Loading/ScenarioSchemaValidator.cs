using System.Text.Json;
using sailflow.scenario.core.Model;

namespace sailflow.scenario.core.Loading;

/// <summary>轻量结构校验（对齐 schemas/scenario.schema.json；不引入 JsonSchema 运行时依赖）。</summary>
public static class ScenarioSchemaValidator
{
    public static IReadOnlyList<string> Validate(ScenarioPackage package)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(package.Id))
            errors.Add("id required");
        if (string.IsNullOrWhiteSpace(package.Suite))
            errors.Add("suite required");
        else if (!string.Equals(package.Suite, "engine", StringComparison.OrdinalIgnoreCase)
                 && !string.Equals(package.Suite, "bizhooks", StringComparison.OrdinalIgnoreCase)
                 && !string.Equals(package.Suite, "oahost", StringComparison.OrdinalIgnoreCase))
            errors.Add("suite must be engine|bizhooks|oahost");
        if (string.IsNullOrWhiteSpace(package.Title))
            errors.Add("title required");
        if (package.Process is null)
            errors.Add("process required");
        else
        {
            var hasFile = !string.IsNullOrWhiteSpace(package.Process.File);
            var hasRef = !string.IsNullOrWhiteSpace(package.Process.Ref);
            if (hasFile == hasRef)
                errors.Add("process.file and process.ref: exactly one required");
        }

        if (package.Companions is { Count: > 0 })
        {
            for (var i = 0; i < package.Companions.Count; i++)
            {
                var companion = package.Companions[i];
                if (companion is null)
                {
                    errors.Add($"companions[{i}] required");
                    continue;
                }
                var hasFile = !string.IsNullOrWhiteSpace(companion.File);
                var hasRef = !string.IsNullOrWhiteSpace(companion.Ref);
                if (hasFile == hasRef)
                    errors.Add($"companions[{i}].file and companions[{i}].ref: exactly one required");
            }
        }

        if (package.Steps is null)
            errors.Add("steps required");
        else if (package.Steps.Count == 0 && package.Snapshot is null)
            errors.Add("steps empty only allowed with snapshot");
        else
        {
            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < package.Steps.Count; i++)
            {
                var step = package.Steps[i];
                if (string.IsNullOrWhiteSpace(step.Verb))
                    errors.Add($"steps[{i}].verb required");
                if (!string.IsNullOrWhiteSpace(step.Id) && !seenIds.Add(step.Id!))
                    errors.Add($"steps[{i}].id duplicate: {step.Id}");
                if (IsQueryVerb(step.Verb))
                {
                    if (string.IsNullOrWhiteSpace(step.Id))
                        errors.Add($"steps[{i}].id required for query verb");
                    if (string.IsNullOrWhiteSpace(step.Actor))
                        errors.Add($"steps[{i}].actor required for query verb");
                }
            }
        }

        if (package.Expect is null)
            errors.Add("expect required");

        if (package.Snapshot is not null)
        {
            var hasFile = !string.IsNullOrWhiteSpace(package.Snapshot.File);
            var hasRef = !string.IsNullOrWhiteSpace(package.Snapshot.Ref);
            if (hasFile && hasRef)
                errors.Add("snapshot.file and snapshot.ref are mutually exclusive");
        }

        return errors;
    }

    public static bool IsQueryVerb(string? verb)
        => !string.IsNullOrWhiteSpace(verb)
           && verb.StartsWith("query", StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<string> ValidateJsonDocument(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var errors = new List<string>();
            if (root.ValueKind != JsonValueKind.Object)
            {
                errors.Add("root must be object");
                return errors;
            }

            RequireString(root, "id", errors);
            RequireString(root, "suite", errors);
            RequireString(root, "title", errors);
            if (!root.TryGetProperty("process", out _))
                errors.Add("process required");
            if (!root.TryGetProperty("steps", out var steps) || steps.ValueKind != JsonValueKind.Array)
                errors.Add("steps required (array)");
            if (!root.TryGetProperty("expect", out _))
                errors.Add("expect required");
            return errors;
        }
        catch (JsonException ex)
        {
            return [$"invalid json: {ex.Message}"];
        }
    }

    static void RequireString(JsonElement root, string name, List<string> errors)
    {
        if (!root.TryGetProperty(name, out var el)
            || el.ValueKind != JsonValueKind.String
            || string.IsNullOrWhiteSpace(el.GetString()))
            errors.Add($"{name} required");
    }
}
