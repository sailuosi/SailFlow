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
                foreach (var key in ot.ContainsActors)
                {
                    var userId = ResolveActorOrUser(key, snapshot);
                    if (!users.Contains(userId))
                    {
                        failures.Add(new AssertFailure
                        {
                            Path = "expect.openTasks.containsActors",
                            Expected = $"{key}→{userId}",
                            Actual = string.Join(",", users)
                        });
                    }
                }
            }

            if (ot.ContainsActivityIds is { Count: > 0 })
            {
                var acts = snapshot.OpenTasks
                    .Select(t => t.ActivityId ?? "")
                    .Where(x => x.Length > 0)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var actId in ot.ContainsActivityIds)
                {
                    if (!acts.Contains(actId))
                    {
                        failures.Add(new AssertFailure
                        {
                            Path = "expect.openTasks.containsActivityIds",
                            Expected = actId,
                            Actual = string.Join(",", acts)
                        });
                    }
                }
            }
        }

        if (expect.Tracks is { Verbs.Count: > 0 } tracks)
        {
            var actual = snapshot.TrackVerbs.Select(NormalizeVerb).ToList();
            var expected = tracks.Verbs.Select(NormalizeVerb).ToList();
            var match = string.Equals(tracks.Match, "exact", StringComparison.OrdinalIgnoreCase)
                ? actual.SequenceEqual(expected, StringComparer.OrdinalIgnoreCase)
                : IsOrderedSubtree(actual, expected);
            if (!match)
            {
                failures.Add(new AssertFailure
                {
                    Path = "expect.tracks.verbs",
                    Expected = string.Join(",", expected) + $" ({tracks.Match})",
                    Actual = string.Join(",", actual)
                });
            }
        }

        if (expect.LogContains is { Count: > 0 })
        {
            var logs = snapshot.LogLines ?? [];
            if (!IsOrderedSubstring(logs, expect.LogContains))
            {
                failures.Add(new AssertFailure
                {
                    Path = "expect.logContains",
                    Expected = string.Join(" → ", expect.LogContains),
                    Actual = logs.Count == 0 ? "<empty>" : string.Join(" | ", logs.Take(20))
                });
            }
        }

        if (expect.StepOutcomes is { Count: > 0 })
        {
            foreach (var want in expect.StepOutcomes)
            {
                var actual = FindStepOutcome(snapshot.StepOutcomes, want.StepId);
                if (actual is null)
                {
                    failures.Add(new AssertFailure
                    {
                        Path = "expect.stepOutcomes",
                        Expected = $"stepId={want.StepId}",
                        Actual = "<missing>"
                    });
                    continue;
                }

                if (want.Success is bool ok && actual.Success != ok)
                {
                    failures.Add(new AssertFailure
                    {
                        Path = $"expect.stepOutcomes[{want.StepId}].success",
                        Expected = ok.ToString(),
                        Actual = actual.Success.ToString()
                    });
                }

                if (!string.IsNullOrWhiteSpace(want.ErrorCode)
                    && !StepErrorMatches(actual, want.ErrorCode!))
                {
                    failures.Add(new AssertFailure
                    {
                        Path = $"expect.stepOutcomes[{want.StepId}].errorCode",
                        Expected = want.ErrorCode,
                        Actual = FormatStepError(actual)
                    });
                }
            }
        }

        return failures;
    }

    static StepOutcomeRecord? FindStepOutcome(IReadOnlyList<StepOutcomeRecord> actual, string? stepId)
    {
        if (string.IsNullOrWhiteSpace(stepId))
            return actual.LastOrDefault();
        return actual.FirstOrDefault(x =>
            string.Equals(x.StepId, stepId, StringComparison.OrdinalIgnoreCase));
    }

    static bool StepErrorMatches(StepOutcomeRecord actual, string needle)
    {
        if (string.IsNullOrWhiteSpace(needle))
            return true;
        return ContainsIgnore(actual.ErrorCode, needle)
               || ContainsIgnore(actual.ReasonCode, needle)
               || ContainsIgnore(actual.Message, needle);
    }

    static bool ContainsIgnore(string? hay, string needle)
        => !string.IsNullOrEmpty(hay)
           && hay.Contains(needle, StringComparison.OrdinalIgnoreCase);

    static string FormatStepError(StepOutcomeRecord o)
        => $"errorCode={o.ErrorCode}; reason={o.ReasonCode}; msg={o.Message}";

    static bool IsOrderedSubstring(IReadOnlyList<string> actual, IReadOnlyList<string> needles)
    {
        if (needles.Count == 0)
            return true;
        var i = 0;
        foreach (var line in actual)
        {
            if (line.Contains(needles[i], StringComparison.OrdinalIgnoreCase))
            {
                i++;
                if (i >= needles.Count)
                    return true;
            }
        }
        return false;
    }

    static string ResolveActorOrUser(string key, ScenarioSnapshot snapshot)
    {
        if (snapshot.ActorUserIds.TryGetValue(key, out var userId))
            return userId;
        return key;
    }

    static bool IsOrderedSubtree(IReadOnlyList<string> actual, IReadOnlyList<string> expected)
    {
        if (expected.Count == 0)
            return true;
        var i = 0;
        foreach (var a in actual)
        {
            if (string.Equals(a, expected[i], StringComparison.OrdinalIgnoreCase))
            {
                i++;
                if (i >= expected.Count)
                    return true;
            }
        }
        return false;
    }

    static bool StatusEquals(string expected, string? actual)
    {
        if (string.IsNullOrWhiteSpace(actual))
            return false;
        return string.Equals(NormalizeStatus(expected), NormalizeStatus(actual), StringComparison.OrdinalIgnoreCase);
    }

    static string NormalizeStatus(string s) => s.Trim().ToLowerInvariant() switch
    {
        "complete" => "completed",
        "completed" => "completed",
        "running" => "running",
        "ready" => "ready",
        "canceled" or "cancelled" => "canceled",
        "discarded" => "discarded",
        "suspended" => "suspended",
        var x => x
    };

    static string NormalizeVerb(string s) => s.Trim().ToLowerInvariant() switch
    {
        "send_back" or "send-back" or "backward" => "sendback",
        "run" or "approve" or "forward" => "forward",
        "resend" or "reversed" => "resend",
        var x => x
    };

    static string FormatStatus(string? name, int? code)
        => code is null ? (name ?? "<null>") : $"{name}({code})";
}
