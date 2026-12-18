using sailflow.scenario.core.Abstractions;
using sailflow.scenario.core.Hooks;
using sailflow.scenario.core.Model;
using sailflow.scenario.core.Pipeline;
using sailflow.scenario.core.Reporting;

namespace sailflow.scenario.bizhooks;

public sealed class HookExpectAssertor : IScenarioAssertor
{
    readonly HookLedger _ledger;

    public HookExpectAssertor(HookLedger ledger)
        => _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));

    public IReadOnlyList<AssertFailure> Assert(ScenarioExpect expect, ScenarioSnapshot snapshot)
    {
        _ = snapshot;
        if (expect.Hooks is null)
            return [];

        var failures = new List<AssertFailure>();
        var actual = _ledger.Snapshot();
        var hooks = expect.Hooks;

        foreach (var never in hooks.Never)
        {
            if (actual.Any(c => string.Equals(c.Hook, never, StringComparison.OrdinalIgnoreCase)))
            {
                failures.Add(new AssertFailure
                {
                    Path = "expect.hooks.never",
                    Expected = $"never {never}",
                    Actual = FormatCalls(actual)
                });
            }
        }

        foreach (var (name, count) in hooks.Counts)
        {
            var n = actual.Count(c => string.Equals(c.Hook, name, StringComparison.OrdinalIgnoreCase));
            if (n != count)
            {
                failures.Add(new AssertFailure
                {
                    Path = $"expect.hooks.counts.{name}",
                    Expected = count.ToString(),
                    Actual = n.ToString()
                });
            }
        }

        if (hooks.Calls.Count > 0)
        {
            var exact = string.Equals(hooks.Match, "exact", StringComparison.OrdinalIgnoreCase);
            var ok = exact
                ? ExactMatch(actual, hooks.Calls)
                : OrderedSubtreeMatch(actual, hooks.Calls);
            if (!ok)
            {
                failures.Add(new AssertFailure
                {
                    Path = "expect.hooks.calls",
                    Expected = string.Join(" → ", hooks.Calls.Select(FormatExpect)) + $" ({hooks.Match})",
                    Actual = FormatCalls(actual)
                });
            }
        }

        return failures;
    }

    static bool OrderedSubtreeMatch(IReadOnlyList<HookCallRecord> actual, IReadOnlyList<HookCallExpect> expected)
    {
        if (expected.Count == 0)
            return true;
        var i = 0;
        foreach (var a in actual)
        {
            if (Matches(a, expected[i]))
            {
                i++;
                if (i >= expected.Count)
                    return true;
            }
        }
        return false;
    }

    static bool ExactMatch(IReadOnlyList<HookCallRecord> actual, IReadOnlyList<HookCallExpect> expected)
    {
        if (actual.Count != expected.Count)
            return false;
        for (var i = 0; i < expected.Count; i++)
        {
            if (!Matches(actual[i], expected[i]))
                return false;
        }
        return true;
    }

    static bool Matches(HookCallRecord actual, HookCallExpect expected)
    {
        if (!string.Equals(actual.Hook, expected.Hook, StringComparison.OrdinalIgnoreCase))
            return false;
        if (!string.IsNullOrWhiteSpace(expected.Event)
            && !string.Equals(actual.Event, expected.Event, StringComparison.OrdinalIgnoreCase))
            return false;
        if (expected.Payload is { Count: > 0 })
        {
            foreach (var (k, v) in expected.Payload)
            {
                if (!actual.Payload.TryGetValue(k, out var av)
                    || !string.Equals(av, v, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
        }
        return true;
    }

    static string FormatExpect(HookCallExpect e)
    {
        var payload = e.Payload is { Count: > 0 }
            ? "{" + string.Join(",", e.Payload.Select(kv => $"{kv.Key}={kv.Value}")) + "}"
            : "";
        return string.IsNullOrWhiteSpace(e.Event) ? $"{e.Hook}{payload}" : $"{e.Hook}/{e.Event}{payload}";
    }

    static string FormatCalls(IReadOnlyList<HookCallRecord> calls)
        => string.Join(" → ", calls.Select(c =>
        {
            var payload = c.Payload.Count == 0
                ? ""
                : "{" + string.Join(",", c.Payload.Select(kv => $"{kv.Key}={kv.Value}")) + "}";
            return string.IsNullOrWhiteSpace(c.Event) ? $"{c.Hook}{payload}" : $"{c.Hook}/{c.Event}{payload}";
        }));
}
