using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using sailflow.scenario.core.Model;
using sailflow.scenario.core.Reporting;

namespace sailflow.scenario.wpf.Models;

public sealed class ScenarioListItem : INotifyPropertyChanged
{
    bool _isChecked;
    string _lastResult = "idle"; // idle | PASS | FAIL | ERROR | SKIP

    public required string Id { get; init; }
    public required string Suite { get; init; }
    public required string Title { get; init; }
    public string? MapsTo { get; init; }
    public required string Group { get; init; }
    public int GroupSort { get; init; }
    public IReadOnlyList<string> Tags { get; init; } = [];
    public bool Experimental { get; init; }
    public required ScenarioPackage Package { get; init; }

    public string TagHint => Tags.Count > 0 ? Tags[0] : Group;

    public bool IsChecked
    {
        get => _isChecked;
        set { if (_isChecked == value) return; _isChecked = value; OnPropertyChanged(); }
    }

    public string LastResult
    {
        get => _lastResult;
        set { if (_lastResult == value) return; _lastResult = value; OnPropertyChanged(); OnPropertyChanged(nameof(DotBrush)); }
    }

    public Brush DotBrush => LastResult switch
    {
        "PASS" => WorkbenchBrushes.Pass,
        "FAIL" or "ERROR" => WorkbenchBrushes.Fail,
        _ => WorkbenchBrushes.IdleDot
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class StreamEntry : INotifyPropertyChanged
{
    string _status = "running";
    ScenarioRunResult? _result;

    public int Seq { get; init; }
    public string SeqLabel => $"#{Seq}";
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Suite { get; init; }

    public string Status
    {
        get => _status;
        set
        {
            if (_status == value) return;
            _status = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(CardBrush));
            OnPropertyChanged(nameof(BadgeBrush));
        }
    }

    public ScenarioRunResult? Result
    {
        get => _result;
        set
        {
            _result = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DurationText));
            OnPropertyChanged(nameof(PiShort));
            OnPropertyChanged(nameof(FailureSummary));
            OnPropertyChanged(nameof(Hint));
            OnPropertyChanged(nameof(HasFailureSummary));
            OnPropertyChanged(nameof(HasHint));
        }
    }

    public string StatusText => Status switch
    {
        "PASS" => "通过",
        "FAIL" => "失败",
        "ERROR" => "错误",
        "SKIP" => "跳过",
        "running" => "运行中…",
        _ => Status
    };

    public string DurationText => Result is null ? "" : $"耗时 {Result.DurationMs} ms";
    public string PiShort => string.IsNullOrWhiteSpace(Result?.ProcessInstanceId)
        ? ""
        : $"实例 {Result!.ProcessInstanceId![..Math.Min(8, Result.ProcessInstanceId.Length)]}…";
    public string FailureSummary
    {
        get
        {
            var f = Result?.Failures.FirstOrDefault();
            if (f is null) return "";
            return $"{f.Path} · 期望 {f.Expected} / 实际 {f.Actual}";
        }
    }
    public bool HasFailureSummary => !string.IsNullOrWhiteSpace(FailureSummary);
    public string Hint => Result?.WorkbenchHint ?? "";
    public bool HasHint => !string.IsNullOrWhiteSpace(Hint);

    public Brush CardBrush => Status switch
    {
        "PASS" => WorkbenchBrushes.Pass,
        "FAIL" or "ERROR" => WorkbenchBrushes.Fail,
        "running" => WorkbenchBrushes.Amber,
        _ => WorkbenchBrushes.Line
    };

    public Brush BadgeBrush => CardBrush;

    public event PropertyChangedEventHandler? PropertyChanged;
    void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class FailureRow
{
    public required string Path { get; init; }
    public string Expected { get; init; } = "";
    public string Actual { get; init; } = "";
}

public sealed class StepRow
{
    public required string Index { get; init; }
    public required string Verb { get; init; }
    public string Actor { get; init; } = "";
    public string Note { get; init; } = "";
    public bool HasNote => !string.IsNullOrWhiteSpace(Note);
}

public sealed class KvRow
{
    public required string Key { get; init; }
    public required string Value { get; init; }
}

public sealed class ScenePanelVm
{
    public required string Title { get; init; }
    public string Summary { get; init; } = "";
    public List<KvRow> Fields { get; init; } = [];
    public List<KvRow> Actors { get; init; } = [];
    public List<SceneCardVm> OpenTasks { get; init; } = [];
    public List<SceneCardVm> Activities { get; init; } = [];
    public List<SceneCardVm> Tasks { get; init; } = [];
    public List<SceneCardVm> Tracks { get; init; } = [];
    public bool HasActors => Actors.Count > 0;
    public bool HasOpenTasks => OpenTasks.Count > 0;
    public bool HasActivities => Activities.Count > 0;
    public bool HasTasks => Tasks.Count > 0;
    public bool HasTracks => Tracks.Count > 0;
}

public sealed class SceneCardVm
{
    public string Title { get; init; } = "";
    public string Badge { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public string Meta { get; init; } = "";
    public string Detail { get; init; } = "";
    public List<string> Chips { get; init; } = [];
    public List<KvRow> Fields { get; init; } = [];
    public bool HasMeta => !string.IsNullOrWhiteSpace(Meta);
    public bool HasDetail => !string.IsNullOrWhiteSpace(Detail);
    public bool HasChips => Chips.Count > 0;
}

public static class WorkbenchBrushes
{
    public static readonly SolidColorBrush Bg0 = Brush("#06090F");
    public static readonly SolidColorBrush Surface = Brush("#0E1622");
    public static readonly SolidColorBrush Surface2 = Brush("#131C2B");
    public static readonly SolidColorBrush Surface3 = Brush("#182334");
    public static readonly SolidColorBrush Ink = Brush("#E8EEF8");
    public static readonly SolidColorBrush InkSoft = Brush("#B7C2D4");
    public static readonly SolidColorBrush Mute = Brush("#7D8BA3");
    public static readonly SolidColorBrush Line = Brush("#243246");
    public static readonly SolidColorBrush LineStrong = Brush("#334761");
    public static readonly SolidColorBrush Cyan = Brush("#3DE0C8");
    public static readonly SolidColorBrush CyanDim = Brush("#1A9F8C");
    public static readonly SolidColorBrush Amber = Brush("#F0B429");
    public static readonly SolidColorBrush Pass = Brush("#3DD68C");
    public static readonly SolidColorBrush Fail = Brush("#FF6B7A");
    public static readonly SolidColorBrush IdleDot = Brush("#334761");
    public static readonly SolidColorBrush OnCyan = Brush("#04140F");

    static SolidColorBrush Brush(string hex)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        b.Freeze();
        return b;
    }
}

public sealed class ChipItem
{
    public required string Text { get; init; }
}
