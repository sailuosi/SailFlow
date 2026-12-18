using sailflow.scenario.core.Abstractions;
using sailflow.scenario.core.Model;
using sailflow.scenario.core.Pipeline;
using sailflow.scenario.core.Reporting;

namespace sailflow.scenario.engine;

public sealed class EngineTableAssertor : IScenarioAssertor
{
    public IReadOnlyList<AssertFailure> Assert(ScenarioExpect expect, ScenarioSnapshot snapshot)
    {
        var failures = new List<AssertFailure>();

        if (expect.ProcessInstance is { } piExpect)
        {
            var actual = snapshot.ProcessStatus;
            if (!string.IsNullOrWhiteSpace(piExpect.Status)
                && !StatusEquals(piExpect.Status!, actual))
            {
                failures.Add(new AssertFailure
                {
                    Path = "expect.processInstance.status",
                    Expected = piExpect.Status,
                    Actual = FormatStatus(actual, snapshot.ProcessStateCode)
                });
            }

            if (piExpect.StatusIn is { Count: > 0 }
                && !piExpect.StatusIn.Any(s => StatusEquals(s, actual)))
            {
                failures.Add(new AssertFailure
                {
                    Path = "expect.processInstance.statusIn",
                    Expected = string.Join("|", piExpect.StatusIn),
                    Actual = FormatStatus(actual, snapshot.ProcessStateCode)
                });
            }

            if (!string.IsNullOrWhiteSpace(piExpect.NotStatus)
                && StatusEquals(piExpect.NotStatus!, actual))
            {
                failures.Add(new AssertFailure
                {
                    Path = "expect.processInstance.notStatus",
                    Expected = "not " + piExpect.NotStatus,
                    Actual = FormatStatus(actual, snapshot.ProcessStateCode)
                });
            }
        }

        if (expect.OpenTasks is { } ot)
        {
            var count = snapshot.OpenTasks.Count;
            if (ot.Count is int expectedCount && count != expectedCount)
            {
                failures.Add(new AssertFailure
                {
                    Path = "expect.openTasks.count",
                    Expected = expectedCount.ToString(),
                    Actual = count.ToString()
                });
            }

            if (ot.ContainsActors is { Count: > 0 })
            {
                var users = snapshot.OpenTasks
                    .Select(t => t.UserId ?? "")
                    .Where(x => x.Length > 0)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var actorKeyOrUserId in ot.ContainsActors)
                {
                    // snapshot 里已是 userId；场景里若写 actor 键，由 Host 解析更佳——骨架先按 userId 比
                    if (!users.Contains(actorKeyOrUserId))
                    {
                        failures.Add(new AssertFailure
                        {
                            Path = "expect.openTasks.containsActors",
                            Expected = actorKeyOrUserId,
                            Actual = string.Join(",", users)
                        });
                    }
                }
            }
        }

        return failures;
    }

    static bool StatusEquals(string expected, string? actual)
    {
        if (string.IsNullOrWhiteSpace(actual))
            return false;
        return string.Equals(Normalize(expected), Normalize(actual), StringComparison.OrdinalIgnoreCase);
    }

    static string Normalize(string s) => s.Trim().ToLowerInvariant() switch
    {
        "complete" => "completed",
        "completed" => "completed",
        "running" => "running",
        "ready" => "ready",
        "canceled" or "cancelled" => "canceled",
        var x => x
    };

    static string FormatStatus(string? name, int? code)
        => code is null ? (name ?? "<null>") : $"{name}({code})";
}
