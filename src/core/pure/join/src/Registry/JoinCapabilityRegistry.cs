using System.Diagnostics;

namespace sailflow.join;

/// <summary>按 Type:string 注册；后写覆盖前者。</summary>
public class JoinCapabilityRegistry
{
    private readonly Dictionary<string, IJoinPolicy> _policies =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> _overridden =
        new(StringComparer.OrdinalIgnoreCase);

    public void Register(IJoinPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        if (string.IsNullOrWhiteSpace(policy.Type))
            throw new ArgumentException("IJoinPolicy.Type is required.", nameof(policy));

        var type = policy.Type.Trim();
        var impl = policy.GetType().FullName ?? policy.GetType().Name;
        if (_policies.TryGetValue(type, out var prev) && prev != null)
        {
            _overridden.Add(type);
            var prevName = prev.GetType().FullName ?? prev.GetType().Name;
            Trace.TraceWarning(
                "[Join] Policy Type '{0}' overridden: {1} -> {2}",
                type, prevName, impl);
        }

        _policies[type] = policy;
    }

    public bool TryGet(string type, out IJoinPolicy? policy)
    {
        policy = null;
        if (string.IsNullOrWhiteSpace(type))
            return false;
        return _policies.TryGetValue(type.Trim(), out policy) && policy != null;
    }

    public IJoinPolicy GetRequired(string type)
    {
        if (TryGet(type, out var policy) && policy != null)
            return policy;
        throw new InvalidOperationException(
            "Join policy Type '" + type + "' is not registered. Call UseJoinPolicies() / useJoinPolicy(...).");
    }

    public bool IsOverridden(string type) =>
        !string.IsNullOrWhiteSpace(type) && _overridden.Contains(type.Trim());

    public IEnumerable<string> Types => _policies.Keys;
}
