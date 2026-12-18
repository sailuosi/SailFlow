using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using sailflow.scenario.bizhooks;
using sailflow.scenario.core.Loading;
using sailflow.scenario.core.Pipeline;
using sailflow.scenario.core.Reporting;
using sailflow.scenario.engine;

namespace sailflow.scenario.wpf;

public partial class MainWindow : Window
{
    readonly string _scenarioRoot;
    readonly string _scenariosRoot;

    public MainWindow()
    {
        InitializeComponent();
        _scenarioRoot = FindScenarioRoot();
        _scenariosRoot = Path.Combine(_scenarioRoot, "scenarios");
        SuiteBox.SelectionChanged += (_, _) => RefreshList();
        RefreshList();
    }

    void Refresh_Click(object sender, RoutedEventArgs e) => RefreshList();

    void RefreshList()
    {
        var suite = SuiteName();
        ScenarioList.Items.Clear();
        foreach (var id in ScenarioLoader.ListScenarioIds(_scenariosRoot, suite))
            ScenarioList.Items.Add(id);
    }

    async void Run_Click(object sender, RoutedEventArgs e)
    {
        if (ScenarioList.SelectedItem is not string id)
        {
            MessageBox.Show("Select a scenario.");
            return;
        }

        RunBtn.IsEnabled = false;
        try
        {
            var suite = SuiteName();
            var package = ScenarioLoader.LoadById(_scenariosRoot, suite, id);
            var (host, assertor) = CreateSuite(suite);
            var runner = new ScenarioRunner(host, assertor);
            var db = Path.Combine(
                _scenarioRoot,
                ".runs",
                string.Equals(suite, "bizhooks", StringComparison.OrdinalIgnoreCase) ? "bizhooks.db" : "scenario.db");
            var result = await runner.RunAsync(package, new RunOptions
            {
                Mode = RunMode.Auto,
                Keep = KeepBox.IsChecked == true,
                DbPath = db
            });
            var sb = new StringBuilder();
            sb.AppendLine($"{result.Result}  {result.Suite}/{result.ScenarioId}  {result.DurationMs}ms");
            if (!string.IsNullOrWhiteSpace(result.ProcessInstanceId))
                sb.AppendLine($"processInstanceId={result.ProcessInstanceId}");
            if (!string.IsNullOrWhiteSpace(result.WorkbenchHint))
                sb.AppendLine(result.WorkbenchHint);
            foreach (var f in result.Failures)
                sb.AppendLine($"{f.Path}: expected={f.Expected} actual={f.Actual}");
            LogBox.Text = sb.ToString();
            ReportWriter.WriteConsole(result);
        }
        catch (Exception ex)
        {
            LogBox.Text = ex.ToString();
        }
        finally
        {
            RunBtn.IsEnabled = true;
        }
    }

    string SuiteName()
        => SuiteBox.SelectedItem is ComboBoxItem item ? $"{item.Content}" : "engine";

    static (sailflow.scenario.core.Abstractions.IScenarioHost Host, sailflow.scenario.core.Abstractions.IScenarioAssertor Assertor) CreateSuite(string suite)
    {
        if (string.Equals(suite, "bizhooks", StringComparison.OrdinalIgnoreCase))
        {
            var (host, assertor, _) = BizHooksHostFactory.Create();
            return (host, assertor);
        }

        return (new EngineScenarioHost(), new EngineTableAssertor());
    }

    static string FindScenarioRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 12 && dir is not null; i++, dir = dir.Parent)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "scenarios"))
                && Directory.Exists(Path.Combine(dir.FullName, "sailflow.scenario.cli")))
                return dir.FullName;
            var nested = Path.Combine(dir.FullName, "tests", "scenario");
            if (Directory.Exists(Path.Combine(nested, "scenarios")))
                return nested;
        }

        throw new InvalidOperationException("Cannot locate tests/scenario root.");
    }
}
