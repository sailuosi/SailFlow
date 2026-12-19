namespace sailflow.scenario.core.Hooks;

public sealed class HookLedger
{
    readonly object _gate = new();
    readonly List<HookCallRecord> _calls = [];
    int _seq;
    bool _suppressNotifier;

    public bool SuppressNotifier
    {
        get { lock (_gate) return _suppressNotifier; }
        set { lock (_gate) _suppressNotifier = value; }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _calls.Clear();
            _seq = 0;
            _suppressNotifier = false;
        }
    }

    public void Append(string hook, string? eventName, string? processInstanceId, IReadOnlyDictionary<string, string>? payload = null)
    {
        lock (_gate)
        {
            _calls.Add(new HookCallRecord
            {
                Seq = ++_seq,
                Hook = hook,
                Event = eventName,
                ProcessInstanceId = processInstanceId,
                Payload = payload is null
                    ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, string>(payload, StringComparer.OrdinalIgnoreCase),
                At = DateTimeOffset.UtcNow
            });
        }
    }

    public IReadOnlyList<HookCallRecord> Snapshot()
    {
        lock (_gate)
            return _calls.ToList();
    }
}

public sealed class HookCallRecord
{
    public int Seq { get; init; }
    public required string Hook { get; init; }
    public string? Event { get; init; }
    public string? ProcessInstanceId { get; init; }
    public IReadOnlyDictionary<string, string> Payload { get; init; }
        = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public DateTimeOffset At { get; init; }
}
