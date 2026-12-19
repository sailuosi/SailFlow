using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using sailflow.scenario.bizhooks;
using sailflow.scenario.core.Loading;
using sailflow.scenario.core.Pipeline;
using sailflow.scenario.core.Reporting;
using sailflow.scenario.engine;
using sailflow.scenario.wpf.Models;
using sailflow.scenario.wpf.Services;

namespace sailflow.scenario.wpf;

public partial class MainWindow : Window
{
    readonly string _scenarioRoot;
    readonly string _scenariosRoot;
    readonly ObservableCollection<ScenarioListItem> _items = [];
    readonly ObservableCollection<StreamEntry> _stream = [];
    readonly Dictionary<string, ScenarioRunResult> _lastById = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, ScenarioRunner> _runners = new(StringComparer.OrdinalIgnoreCase);
    CollectionViewSource? _viewSource;
    int _streamSeq;
    bool _suppressCheckAll;
    bool _busy;

    public MainWindow()
    {
        InitializeComponent();
        _scenarioRoot = FindScenarioRoot();
        _scenariosRoot = Path.Combine(_scenarioRoot, "scenarios");

        _viewSource = (CollectionViewSource)FindResource("ScenarioViewSource");
        _viewSource.Source = _items;
        _viewSource.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ScenarioListItem.Group)));
        _viewSource.SortDescriptions.Add(new SortDescription(nameof(ScenarioListItem.GroupSort), ListSortDirection.Ascending));
        _viewSource.SortDescriptions.Add(new SortDescription(nameof(ScenarioListItem.Id), ListSortDirection.Ascending));
        ScenarioList.ItemsSource = _viewSource.View;

        StreamList.ItemsSource = _stream;
        FilterBox.GotFocus += (_, _) =>
        {
            if (FilterBox.Text == "过滤编号 / 标签")
            {
                FilterBox.Text = "";
                FilterBox.Foreground = (Brush)FindResource("InkBrush");
            }
        };
        FilterBox.LostFocus += (_, _) => EnsureFilterPlaceholder();
        EnsureFilterPlaceholder();

        Loaded += (_, _) => RefreshList();
    }

    void EnsureFilterPlaceholder()
    {
        if (string.IsNullOrWhiteSpace(FilterBox.Text))
        {
            FilterBox.Text = "过滤编号 / 标签";
            FilterBox.Foreground = (Brush)FindResource("MuteBrush");
        }
    }

    string FilterQuery
    {
        get
        {
            var t = FilterBox.Text?.Trim() ?? "";
            return t is "" or "过滤编号 / 标签" ? "" : t;
        }
    }

    string SuiteName()
    {
        if (SuiteBox.SelectedItem is ComboBoxItem item && item.Tag is string tag)
            return tag;
        return "engine";
    }

    void ScenarioView_Filter(object sender, FilterEventArgs e)
    {
        if (e.Item is not ScenarioListItem item)
        {
            e.Accepted = false;
            return;
        }

        if (!string.Equals(item.Suite, SuiteName(), StringComparison.OrdinalIgnoreCase))
        {
            e.Accepted = false;
            return;
        }

        var q = FilterQuery;
        if (string.IsNullOrEmpty(q))
        {
            e.Accepted = true;
            return;
        }

        var hay = string.Join(' ', new[] { item.Id, item.Title, item.MapsTo, item.Group }.Concat(item.Tags));
        e.Accepted = hay.Contains(q, StringComparison.OrdinalIgnoreCase);
    }

    void Refresh_Click(object sender, RoutedEventArgs e) => RefreshList();

    void RefreshList()
    {
        var suite = SuiteName();
        var selectedId = (ScenarioList.SelectedItem as ScenarioListItem)?.Id;
        var checkedIds = _items.Where(i => i.IsChecked).Select(i => i.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

        _items.Clear();
        foreach (var id in ScenarioLoader.ListScenarioIds(_scenariosRoot, suite))
        {
            try
            {
                var pkg = ScenarioLoader.LoadById(_scenariosRoot, suite, id);
                if (pkg.Experimental)
                    continue;
                var group = VerbGroupCatalog.Resolve(pkg);
                var item = new ScenarioListItem
                {
                    Id = pkg.Id,
                    Suite = pkg.Suite,
                    Title = pkg.Title,
                    MapsTo = pkg.MapsTo,
                    Group = group,
                    GroupSort = VerbGroupCatalog.SortIndex(group),
                    Tags = pkg.Tags,
                    Experimental = pkg.Experimental,
                    Package = pkg,
                    IsChecked = checkedIds.Contains(pkg.Id),
                    LastResult = _lastById.TryGetValue(pkg.Id, out var r) ? r.Result : "idle"
                };
                item.PropertyChanged += (_, args) =>
                {
                    if (args.PropertyName == nameof(ScenarioListItem.IsChecked))
                        UpdateCheckedUi();
                };
                _items.Add(item);
            }
            catch (Exception ex)
            {
                AppendLog($"加载失败 {id}: {ex.Message}", bad: true);
            }
        }

        _viewSource?.View.Refresh();
        ListCountText.Text = VisibleItems().Count().ToString();
        UpdateCheckedUi();

        if (!string.IsNullOrEmpty(selectedId))
        {
            var again = _items.FirstOrDefault(i => i.Id == selectedId);
            if (again is not null)
                ScenarioList.SelectedItem = again;
        }
        else if (_items.Count > 0)
            ScenarioList.SelectedIndex = 0;

        ShowSelectedDetail(preserveResult: true);
    }

    IEnumerable<ScenarioListItem> VisibleItems()
    {
        if (_viewSource?.View is null)
            return _items.Where(i => string.Equals(i.Suite, SuiteName(), StringComparison.OrdinalIgnoreCase));
        return _viewSource.View.Cast<ScenarioListItem>();
    }

    void SuiteBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        foreach (var i in _items) i.IsChecked = false;
        RefreshList();
    }

    void FilterBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!IsLoaded) return;
        _viewSource?.View.Refresh();
        ListCountText.Text = VisibleItems().Count().ToString();
        UpdateCheckedUi();
    }

    void UpdateCheckedUi()
    {
        var visible = VisibleItems().ToList();
        var checkedAll = _items.Count(i => i.IsChecked);
        var visibleChecked = visible.Count(i => i.IsChecked);
        if (checkedAll == 0)
            CheckedHintText.Text = ScenarioList.SelectedItem is ScenarioListItem
                ? "未勾选 · 将跑选中项"
                : "已选 0";
        else
            CheckedHintText.Text = checkedAll == visibleChecked
                ? $"已勾选 {checkedAll}"
                : $"已勾选 {checkedAll} · 可见 {visibleChecked}";
        BatchRunBtn.IsEnabled = !_busy && CanRunFromList();

        _suppressCheckAll = true;
        CheckAllBox.IsChecked = visible.Count > 0 && visible.All(i => i.IsChecked);
        _suppressCheckAll = false;
    }

    bool CanRunFromList()
        => _items.Any(i => i.IsChecked) || ScenarioList.SelectedItem is ScenarioListItem;

    void CheckAll_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressCheckAll) return;
        var on = CheckAllBox.IsChecked == true;
        foreach (var i in VisibleItems())
            i.IsChecked = on;
        UpdateCheckedUi();
    }

    void ScenarioCheck_Changed(object sender, RoutedEventArgs e) => UpdateCheckedUi();

    void ScenarioRow_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is ScenarioListItem item)
            ScenarioList.SelectedItem = item;
    }

    void ScenarioList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        ShowSelectedDetail(preserveResult: true);
        ShowSingleView();
        UpdateCheckedUi();
    }

    void ViewTab_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        if (TabStream.IsChecked == true)
            ShowStreamView();
        else
            ShowSingleView();
    }

    void ShowSingleView()
    {
        ViewSingle.Visibility = Visibility.Visible;
        ViewStream.Visibility = Visibility.Collapsed;
        TabSingle.IsChecked = true;
    }

    void ShowStreamView()
    {
        ViewSingle.Visibility = Visibility.Collapsed;
        ViewStream.Visibility = Visibility.Visible;
        TabStream.IsChecked = true;
        RefreshStreamSummary();
    }

    void ShowSelectedDetail(bool preserveResult)
    {
        if (ScenarioList.SelectedItem is not ScenarioListItem item)
        {
            ClearDetail();
            return;
        }

        HeadId.Text = item.Id;
        HeadTitle.Text = item.Title;
        var chips = new List<ChipItem>();
        if (!string.IsNullOrWhiteSpace(item.MapsTo))
            chips.Add(new ChipItem { Text = $"映射 {item.MapsTo}" });
        chips.AddRange(item.Tags.Select(t => new ChipItem { Text = $"标签 {t}" }));
        HeadChips.ItemsSource = chips;

        SidePanelTitle.Text = "现场快照";
        StepList.ItemsSource = item.Package.Steps.Select((s, i) => new StepRow
        {
            Index = (i + 1).ToString("00"),
            Verb = s.Verb,
            Actor = s.Actor ?? "",
            Note = s.Note ?? ""
        }).ToList();

        if (preserveResult && _lastById.TryGetValue(item.Id, out var cached))
            ApplyResult(cached, item, KeepBox.IsChecked == true);
        else
            ClearResultPanel();
    }

    void ClearDetail()
    {
        HeadId.Text = "—";
        HeadTitle.Text = "尚未选择场景";
        HeadChips.ItemsSource = null;
        StepList.ItemsSource = null;
        ClearResultPanel();
    }

    void ClearResultPanel()
    {
        StatusValue.Text = "—";
        StatusValue.Foreground = (Brush)FindResource("MuteBrush");
        ResultHero.BorderBrush = (Brush)FindResource("LineBrush");
        ResultHero.Background = (Brush)FindResource("SurfaceBrush");
        HeroMeta.Text = "选中场景后点击「运行」";
        HintText.Text = "失败或勾选「保留实例」时显示对接提示";
        FailGrid.ItemsSource = null;
        FailCountText.Text = "0";
        FailPanelTitle.Text = "调试轨迹";
        ScenePanels.ItemsSource = null;
        BtnCopyPi.IsEnabled = false;
        BtnCopyHint.IsEnabled = false;
        BtnCopyDb.IsEnabled = false;
        BtnCopyPi.Tag = null;
        BtnCopyHint.Tag = null;
        BtnCopyDb.Tag = null;
    }

    void ApplyResult(ScenarioRunResult result, ScenarioListItem? item, bool keep)
    {
        var status = NormalizeResult(result.Result);
        var fail = status is "FAIL" or "ERROR";
        var pass = status == "PASS";
        StatusValue.Text = status switch
        {
            "PASS" => "通过",
            "FAIL" => "失败",
            "ERROR" => "错误",
            "SKIP" => "跳过",
            _ => result.Result
        };
        StatusValue.Foreground = fail
            ? (Brush)FindResource("FailBrush")
            : pass
                ? (Brush)FindResource("PassBrush")
                : (Brush)FindResource("MuteBrush");
        ResultHero.BorderBrush = fail
            ? (Brush)FindResource("FailBrush")
            : pass
                ? (Brush)FindResource("PassBrush")
                : (Brush)FindResource("LineBrush");
        ResultHero.Background = fail
            ? new SolidColorBrush(Color.FromArgb(0x28, 0xFF, 0x6B, 0x7A))
            : pass
                ? new SolidColorBrush(Color.FromArgb(0x22, 0x3D, 0xD6, 0x8C))
                : (Brush)FindResource("SurfaceBrush");

        var piShort = string.IsNullOrWhiteSpace(result.ProcessInstanceId)
            ? "—"
            : result.ProcessInstanceId![..Math.Min(8, result.ProcessInstanceId.Length)] + "…";
        HeroMeta.Text =
            $"耗时 {result.DurationMs} ms    实例 {piShort}    保留实例 {(keep ? "开" : "关")}";
        HintText.Text = string.IsNullOrWhiteSpace(result.WorkbenchHint)
            ? (keep
                ? "已勾选保留实例；通过时也可能无 Hint"
                : "失败或勾选「保留实例」时显示对接提示")
            : result.WorkbenchHint!;

        // 失败对照：断言失败置顶，其余为调试钩子 / 通知 / 日志轨迹（对齐 OA DebugConsole）
        var rows = new List<FailureRow>();
        foreach (var f in result.Failures)
        {
            rows.Add(new FailureRow
            {
                Path = f.Path.StartsWith("断言", StringComparison.Ordinal) ? f.Path : $"断言 · {f.Path}",
                Expected = f.Expected ?? "",
                Actual = string.IsNullOrWhiteSpace(f.Actual) ? (f.Message ?? "") : f.Actual!
            });
        }

        foreach (var t in result.Traces)
        {
            rows.Add(new FailureRow
            {
                Path = t.Path,
                Expected = t.Expected ?? "",
                Actual = t.Actual ?? ""
            });
        }

        // 无结构化轨迹时回落纯文本日志
        if (rows.Count == 0 && result.LogLines.Count > 0)
        {
            foreach (var line in result.LogLines)
            {
                rows.Add(new FailureRow { Path = "日志", Expected = "", Actual = line });
            }
        }

        FailGrid.ItemsSource = rows;
        FailCountText.Text = rows.Count.ToString();
        FailPanelTitle.Text = result.Failures.Count > 0 ? "失败对照" : "调试轨迹";

        var panels = new List<ScenePanelVm>();
        if (result.SceneBefore is not null)
            panels.Add(ToScenePanel("执行前", result.SceneBefore));
        if (result.SceneAfter is not null)
            panels.Add(ToScenePanel("执行后", result.SceneAfter));
        if (panels.Count == 0)
        {
            panels.Add(new ScenePanelVm
            {
                Title = "现场",
                Summary = "运行后显示执行前/后实例对照",
                Fields =
                [
                    new KvRow { Key = "库路径", Value = result.DbPath ?? "" },
                    new KvRow { Key = "流程实例", Value = result.ProcessInstanceId ?? "" },
                    new KvRow { Key = "结果", Value = status },
                    new KvRow { Key = "消息", Value = result.Message ?? "" }
                ]
            });
        }
        else
        {
            // 附加运行元信息到执行后
            var after = panels[^1];
            after.Fields.Insert(0, new KvRow { Key = "库路径", Value = result.DbPath ?? "" });
            if (!string.IsNullOrWhiteSpace(result.Message))
                after.Fields.Add(new KvRow { Key = "消息", Value = result.Message! });
        }

        ScenePanels.ItemsSource = panels;

        BtnCopyPi.IsEnabled = !string.IsNullOrWhiteSpace(result.ProcessInstanceId);
        BtnCopyHint.IsEnabled = !string.IsNullOrWhiteSpace(result.WorkbenchHint);
        BtnCopyDb.IsEnabled = !string.IsNullOrWhiteSpace(result.DbPath);
        BtnCopyPi.Tag = result.ProcessInstanceId;
        BtnCopyHint.Tag = result.WorkbenchHint;
        BtnCopyDb.Tag = result.DbPath;

        if (item is not null)
            item.LastResult = status;

        if (result.LogLines.Count > 0)
            LogDock.Text = string.Join(Environment.NewLine, result.LogLines);
        else
            LogDock.Text = $"[{status}] {result.Suite}/{result.ScenarioId} ({result.DurationMs} ms)";
    }

    static ScenePanelVm ToScenePanel(string title, SceneView scene) => new()
    {
        Title = title,
        Summary = string.IsNullOrWhiteSpace(scene.Summary)
            ? (scene.ProcessInstanceId ?? "尚无实例")
            : scene.Summary,
        Fields = scene.ProcessFields.Select(f => new KvRow { Key = f.Key, Value = f.Value }).ToList(),
        Actors = scene.SeedActors.Select(f => new KvRow { Key = f.Key, Value = f.Value }).ToList(),
        OpenTasks = scene.OpenTasks.Select(ToCard).ToList(),
        Activities = scene.Activities.Select(ToCard).ToList(),
        Tasks = scene.Tasks.Select(ToCard).ToList(),
        Tracks = scene.Tracks.Select(ToCard).ToList()
    };

    static SceneCardVm ToCard(SceneCard card) => new()
    {
        Title = card.Title,
        Badge = card.Badge,
        Subtitle = card.Subtitle,
        Meta = card.Meta,
        Detail = card.Detail,
        Chips = card.Chips.ToList(),
        Fields = card.Fields.Select(f => new KvRow { Key = f.Key, Value = f.Value }).ToList()
    };

    void SceneCardTitle_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.DataContext is not SceneCardVm card)
            return;
        var dlg = new SceneDetailWindow(card) { Owner = this };
        dlg.ShowDialog();
    }

    void SetBusy(bool on, string? batchLabel = null)
    {
        _busy = on;
        RunBtn.IsEnabled = !on;
        BatchRunBtn.IsEnabled = !on && CanRunFromList();
        RefreshBtn.IsEnabled = !on;
        SuiteBox.IsEnabled = !on;
        RunBtn.Content = on ? (batchLabel ?? "运行中…") : "运行";
        BatchRunBtn.Content = on ? (batchLabel ?? "运行中…") : "运行";
    }

    async void RunSelected_Click(object sender, RoutedEventArgs e)
    {
        if (ScenarioList.SelectedItem is not ScenarioListItem item) return;
        ShowSingleView();
        await RunOneAsync(item, appendStream: true);
    }

    async void BatchRun_Click(object sender, RoutedEventArgs e)
    {
        var queue = _items.Where(i => i.IsChecked
                                     && string.Equals(i.Suite, SuiteName(), StringComparison.OrdinalIgnoreCase))
            .ToList();
        // 未勾选时：对当前选中项生效
        if (queue.Count == 0)
        {
            if (ScenarioList.SelectedItem is not ScenarioListItem selected)
            {
                MessageBox.Show(this, "请勾选场景，或先选中一项。", "运行", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            ShowSingleView();
            await RunOneAsync(selected, appendStream: true);
            return;
        }

        ShowStreamView();
        _stream.Clear();
        _streamSeq = 0;
        RefreshStreamSummary();
        StreamEmpty.Visibility = Visibility.Collapsed;

        SetBusy(true, "批量中…");
        var pass = 0;
        var fail = 0;
        try
        {
            foreach (var item in queue)
            {
                ScenarioList.SelectedItem = item;
                var result = await RunOneAsync(item, appendStream: true, switchToSingle: false);
                if (NormalizeResult(result.Result) == "PASS") pass++;
                else fail++;
            }

            AppendLog($"批量完成：通过 {pass} · 失败 {fail}", bad: fail > 0);
        }
        finally
        {
            SetBusy(false);
        }
    }

    async Task<ScenarioRunResult> RunOneAsync(ScenarioListItem item, bool appendStream, bool switchToSingle = true)
    {
        if (switchToSingle)
            ShowSingleView();

        if (switchToSingle)
            SetBusy(true);
        StreamEntry? entry = null;
        if (appendStream)
        {
            _streamSeq++;
            entry = new StreamEntry
            {
                Seq = _streamSeq,
                Id = item.Id,
                Title = item.Title,
                Suite = item.Suite,
                Status = "running"
            };
            _stream.Add(entry);
            StreamEmpty.Visibility = Visibility.Collapsed;
            RefreshStreamSummary();
            ShowStreamViewIfBatching(switchToSingle);
            await Dispatcher.InvokeAsync(() => StreamScroll.ScrollToEnd());
        }

        AppendLog($"正在运行 {item.Suite}/{item.Id} …");
        var keep = KeepBox.IsChecked == true;
        try
        {
            var result = await Task.Run(() => ExecuteScenario(item, keep));
            _lastById[item.Id] = result;
            var status = NormalizeResult(result.Result);
            item.LastResult = status;
            if (entry is not null)
            {
                entry.Status = status;
                entry.Result = result;
            }

            if (switchToSingle || ScenarioList.SelectedItem == item)
                ApplyResult(result, item, keep);

            RefreshStreamSummary();
            await Dispatcher.InvokeAsync(() => StreamScroll.ScrollToEnd());
            return result;
        }
        catch (Exception ex)
        {
            var err = new ScenarioRunResult
            {
                ScenarioId = item.Id,
                Suite = item.Suite,
                Mode = "auto",
                Result = "ERROR",
                Phase = "run",
                DurationMs = 0,
                Message = ex.Message,
                Failures = [new AssertFailure { Path = "exception", Expected = "", Actual = ex.Message }]
            };
            _lastById[item.Id] = err;
            item.LastResult = "ERROR";
            if (entry is not null)
            {
                entry.Status = "ERROR";
                entry.Result = err;
            }

            if (switchToSingle || ScenarioList.SelectedItem == item)
                ApplyResult(err, item, keep);
            AppendLog(ex.ToString(), bad: true);
            RefreshStreamSummary();
            return err;
        }
        finally
        {
            if (switchToSingle)
                SetBusy(false);
        }
    }

    void ShowStreamViewIfBatching(bool switchToSingle)
    {
        if (!switchToSingle)
            ShowStreamView();
    }

    ScenarioRunner GetRunner(string suite)
    {
        lock (_runners)
        {
            if (_runners.TryGetValue(suite, out var existing))
                return existing;
            var (host, assertor) = CreateSuite(suite);
            var runner = new ScenarioRunner(host, assertor);
            _runners[suite] = runner;
            return runner;
        }
    }

    ScenarioRunResult ExecuteScenario(ScenarioListItem item, bool keep)
    {
        var suite = item.Suite;
        var runner = GetRunner(suite);
        var db = Path.Combine(
            _scenarioRoot,
            ".runs",
            string.Equals(suite, "bizhooks", StringComparison.OrdinalIgnoreCase) ? "bizhooks.db" : "scenario.db");
        return runner.RunAsync(item.Package, new RunOptions
        {
            Mode = RunMode.Auto,
            Keep = keep,
            DbPath = db
        }).GetAwaiter().GetResult();
    }

    /// <summary>Runner 产出 passed/failed/error；工作台统一成 PASS/FAIL/ERROR。</summary>
    static string NormalizeResult(string? result) => result?.Trim().ToLowerInvariant() switch
    {
        "passed" or "pass" => "PASS",
        "failed" or "fail" => "FAIL",
        "error" => "ERROR",
        "skip" or "skipped" => "SKIP",
        _ => string.IsNullOrWhiteSpace(result) ? "idle" : result!
    };

    void RefreshStreamSummary()
    {
        var done = _stream.Where(s => s.Status != "running").ToList();
        StreamTotalRun.Text = _stream.Count.ToString();
        StreamPassRun.Text = done.Count(s => s.Status == "PASS").ToString();
        StreamFailRun.Text = done.Count(s => s.Status is "FAIL" or "ERROR").ToString();
        StreamTabHint.Text = $"流水 {_stream.Count} 条";
        StreamEmpty.Visibility = _stream.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void StreamCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not StreamEntry entry)
            return;
        var item = _items.FirstOrDefault(i => i.Id == entry.Id);
        if (item is null) return;
        ScenarioList.SelectedItem = item;
        var keep = KeepBox.IsChecked == true;
        if (entry.Result is not null)
            ApplyResult(entry.Result, item, keep);
        else if (_lastById.TryGetValue(entry.Id, out var cached))
            ApplyResult(cached, item, keep);
        ShowSingleView();
    }

    void CopyPi_Click(object sender, RoutedEventArgs e) => CopyTag(BtnCopyPi.Tag as string);
    void CopyHint_Click(object sender, RoutedEventArgs e) => CopyTag(BtnCopyHint.Tag as string);
    void CopyDb_Click(object sender, RoutedEventArgs e) => CopyTag(BtnCopyDb.Tag as string);

    void CopyTag(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        try
        {
            Clipboard.SetText(text);
            AppendLog("已复制到剪贴板");
        }
        catch (Exception ex)
        {
            AppendLog("复制失败: " + ex.Message, bad: true);
        }
    }

    void AppendLog(string line, bool bad = false)
    {
        var prefix = bad ? "[!] " : "";
        if (LogDock.Text is "// 运行日志" or "")
            LogDock.Text = prefix + line;
        else
            LogDock.Text += Environment.NewLine + prefix + line;
    }

    static (sailflow.scenario.core.Abstractions.IScenarioHost Host, sailflow.scenario.core.Abstractions.IScenarioAssertor Assertor)
        CreateSuite(string suite)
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
