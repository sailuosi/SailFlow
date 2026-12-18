namespace sailflow.scenario.tests;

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
