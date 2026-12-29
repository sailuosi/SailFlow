using sailflow.log;
using sailflow.scenario.core.Reporting;

namespace sailflow.scenario.engine;

/// <summary>进程内日志 / 调试轨迹收集，供 expect.logContains 与工作台「失败对照」。</summary>
public sealed class ScenarioLogCapture : ISailLogger
{
    // 仅用于当前场景的同步钩子故障注入，按实例隔离。
    internal string? FailSplitInstance { get; set; }
    internal string? FailLifecycleInstance { get; set; }

    readonly object _gate = new();
    readonly List<string> _lines = [];
    readonly List<AssertFailure> _traces = [];

    public void Clear()
    {
        lock (_gate)
        {
            _lines.Clear();
            _traces.Clear();
        }
    }

    public IReadOnlyList<string> Snapshot()
    {
        lock (_gate)
            return _lines.ToList();
    }

    public IReadOnlyList<AssertFailure> SnapshotTraces()
    {
        lock (_gate)
            return _traces.ToList();
    }

    public void Append(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return;
        lock (_gate)
            _lines.Add(line);
    }

    /// <summary>结构化调试行（钩子/通知/步骤），同时写入纯文本日志。</summary>
    public void AddTrace(string path, string? expected, string? actual)
    {
        var p = string.IsNullOrWhiteSpace(path) ? "trace" : path.Trim();
        var e = expected ?? "";
        var a = actual ?? "";
        lock (_gate)
        {
            _traces.Add(new AssertFailure { Path = p, Expected = e, Actual = a });
            _lines.Add($"{p} | {e} | {a}");
        }
    }

    public bool IsEnabled(SailLogLevel level) => level >= SailLogLevel.Debug;

    public void Trace(string category, string message) => Write(category, message);
    public void Debug(string category, string message) => Write(category, message);
    public void Message(string category, string message) => Write(category, message);
    public void Warning(string category, string message) => Write(category, message);
    public void Error(string category, string message) => Write(category, message);
    public void Error(string category, string message, Exception ex) =>
        Write(category, message + " | " + ex.GetType().Name + ": " + ex.Message);

    public void Debug(string category, string format, params object[] args) =>
        Debug(category, SafeFormat(format, args));
    public void Message(string category, string format, params object[] args) =>
        Message(category, SafeFormat(format, args));
    public void Warning(string category, string format, params object[] args) =>
        Warning(category, SafeFormat(format, args));
    public void Error(string category, Exception ex, string format, params object[] args) =>
        Error(category, SafeFormat(format, args), ex);

    void Write(string category, string message) =>
        Append($"[{category}] {message}");

    static string SafeFormat(string format, object[] args)
    {
        try { return string.Format(format, args); }
        catch { return format; }
    }
}
