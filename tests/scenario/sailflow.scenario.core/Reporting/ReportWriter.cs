using System.Text.Json;
using System.Text.Json.Serialization;

namespace sailflow.scenario.core.Reporting;

public static class ReportWriter
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static void WriteConsole(ScenarioRunResult result)
    {
        var mark = result.Result switch
        {
            "passed" => "PASS",
            "failed" => "FAIL",
            _ => "ERROR"
        };
        Console.WriteLine($"[{mark}] {result.Suite}/{result.ScenarioId} ({result.DurationMs} ms)");
        if (!string.IsNullOrWhiteSpace(result.Phase))
            Console.WriteLine($"  phase: {result.Phase}");
        if (!string.IsNullOrWhiteSpace(result.ProcessInstanceId))
            Console.WriteLine($"  processInstanceId: {result.ProcessInstanceId}");
        if (!string.IsNullOrWhiteSpace(result.DbPath))
            Console.WriteLine($"  db: {result.DbPath}");
        if (!string.IsNullOrWhiteSpace(result.Message))
            Console.WriteLine($"  message: {result.Message}");
        foreach (var f in result.Failures)
        {
            Console.WriteLine($"  - {f.Path}: expected={f.Expected} actual={f.Actual} {f.Message}");
        }
    }

    public static void WriteJson(ScenarioRunResult result, string path)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        File.WriteAllText(path, JsonSerializer.Serialize(result, JsonOptions));
    }

    public static int ToExitCode(ScenarioRunResult result) =>
        result.Result switch
        {
            "passed" => 0,
            "failed" => 1,
            _ => 2
        };
}
