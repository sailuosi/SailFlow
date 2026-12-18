using sailflow.log;

namespace sailflow.scenario.engine;

/// <summary>进程内日志收集，供 expect.logContains。</summary>
public sealed class ScenarioLogCapture : ISailLogger
{
    readonly object _gate = new();
    readonly List<string> _lines = [];

    public void Clear()
    {
        lock (_gate)
            _lines.Clear();
    }

    public IReadOnlyList<string> Snapshot()
    {
        lock (_gate)
            return _lines.ToList();
    }

    public void Append(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return;
        lock (_gate)
            _lines.Add(line);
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
