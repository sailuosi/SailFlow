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

            if (piExpect.EndedDateTimeEmpty == true && snapshot.EndedDateTime != null)
            {
                failures.Add(new AssertFailure
                {
                    Path = "expect.processInstance.endedDateTimeEmpty",
                    Expected = "empty",
                    Actual = snapshot.EndedDateTime.Value.ToString("o")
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

        if (expect.LeftSeats is { Count: > 0 })
        {
            foreach (var seat in expect.LeftSeats)
            {
                var userId = string.IsNullOrWhiteSpace(seat.Actor)
                    ? null
                    : ResolveActorOrUser(seat.Actor!, snapshot);
                var hit = snapshot.LeftSeats.Any(s =>
                    (userId is null || string.Equals(s.UserId, userId, StringComparison.OrdinalIgnoreCase))
                    && (string.IsNullOrWhiteSpace(seat.ActivityId)
                        || string.Equals(s.ActivityId, seat.ActivityId, StringComparison.OrdinalIgnoreCase))
                    && StateEquals(seat.TaskState, s.TaskState)
                    && StateEquals(seat.ActivityState, s.ActivityState));
                if (!hit)
                {
                    var actual = string.Join("; ", snapshot.LeftSeats.Select(s =>
                        $"{s.UserId}:{s.ActivityId}:{s.TaskState}/{s.ActivityState}"));
                    failures.Add(new AssertFailure
                    {
                        Path = "expect.leftSeats",
                        Expected = $"{seat.Actor ?? "*"} {seat.ActivityId ?? "*"} {seat.TaskState}/{seat.ActivityState} → {userId}",
                        Actual = actual
                    });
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

        if (expect.Tracks is { CommandVerbs.Count: > 0 } commandTracks)
        {
            var actual = snapshot.CommandTrackVerbs.Select(NormalizeVerb).ToList();
            var expected = commandTracks.CommandVerbs.Select(NormalizeVerb).ToList();
            var match = string.Equals(commandTracks.Match, "exact", StringComparison.OrdinalIgnoreCase)
                ? actual.SequenceEqual(expected, StringComparer.OrdinalIgnoreCase)
                : IsOrderedSubtree(actual, expected);
            if (!match)
            {
                failures.Add(new AssertFailure
                {
                    Path = "expect.tracks.commandVerbs",
                    Expected = string.Join(",", expected) + $" ({commandTracks.Match})",
                    Actual = string.Join(",", actual)
                });
            }
        }

        if (expect.Tracks is { InvalidForwardFrom.Count: > 0 } invalidTracks)
        {
            var actual = snapshot.InvalidForwardFrom
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .ToList();
            foreach (var activityId in invalidTracks.InvalidForwardFrom)
            {
                if (string.IsNullOrWhiteSpace(activityId))
                    continue;
                if (actual.Any(x => string.Equals(x, activityId.Trim(), StringComparison.OrdinalIgnoreCase)))
                    continue;
                failures.Add(new AssertFailure
                {
                    Path = "expect.tracks.invalidForwardFrom",
                    Expected = activityId,
                    Actual = actual.Count == 0 ? "(none)" : string.Join(",", actual)
                });
            }
        }

        if (expect.Tracks is { InvalidRunFrom.Count: > 0 } invalidRuns)
        {
            var actual = snapshot.InvalidRunFrom
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .ToList();
            foreach (var activityId in invalidRuns.InvalidRunFrom)
            {
                if (string.IsNullOrWhiteSpace(activityId))
                    continue;
                if (actual.Any(x => string.Equals(x, activityId.Trim(), StringComparison.OrdinalIgnoreCase)))
                    continue;
                failures.Add(new AssertFailure
                {
                    Path = "expect.tracks.invalidRunFrom",
                    Expected = activityId,
                    Actual = actual.Count == 0 ? "(none)" : string.Join(",", actual)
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

        if (expect.Queries is { Count: > 0 })
            AssertQueries(expect.Queries, snapshot, failures);

        return failures;
    }

    static void AssertQueries(
        IReadOnlyList<QueryExpect> wants,
        ScenarioSnapshot snapshot,
        List<AssertFailure> failures)
    {
        for (var i = 0; i < wants.Count; i++)
        {
            var want = wants[i];
            var path = $"expect.queries[{want.StepId ?? i.ToString()}]";
            if (string.IsNullOrWhiteSpace(want.StepId)
                || !snapshot.Queries.TryGetValue(want.StepId, out var actual))
            {
                failures.Add(new AssertFailure
                {
                    Path = path,
                    Expected = $"stepId={want.StepId}",
                    Actual = "<missing capture>"
                });
                continue;
            }

            if (!string.IsNullOrWhiteSpace(actual.Error))
            {
                failures.Add(new AssertFailure
                {
                    Path = path + ".error",
                    Expected = "<success>",
                    Actual = actual.Error
                });
            }

            if (!string.IsNullOrWhiteSpace(want.Verb)
                && !string.Equals(want.Verb, actual.Verb, StringComparison.OrdinalIgnoreCase))
            {
                failures.Add(new AssertFailure
                {
                    Path = path + ".verb",
                    Expected = want.Verb,
                    Actual = actual.Verb
                });
            }

            var items = InboxOrViewItems(actual);
            if (want.Empty is true && items.Count != 0)
            {
                failures.Add(new AssertFailure
                {
                    Path = path + ".empty",
                    Expected = "true",
                    Actual = items.Count.ToString()
                });
            }

            if (want.Count is int expectedCount && items.Count != expectedCount)
            {
                failures.Add(new AssertFailure
                {
                    Path = path + ".count",
                    Expected = expectedCount.ToString(),
                    Actual = items.Count.ToString()
                });
            }

            AssertActorSet(path + ".containsActors", want.ContainsActors, items, snapshot, failures, mustContain: true);
            AssertActorSet(path + ".excludesActors", want.ExcludesActors, items, snapshot, failures, mustContain: false);
            AssertIdSet(path + ".activityIds", want.ActivityIds, items.Select(x => x.ActivityId), failures);
            AssertIdSet(path + ".activityNames", want.ActivityNames, items.Select(x => x.ActivityName), failures);

            if (!string.IsNullOrWhiteSpace(want.TaskState))
            {
                var states = items.Select(x => x.TaskState ?? "").Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                if (states.Count == 0 || states.Any(s => !string.Equals(s, want.TaskState, StringComparison.OrdinalIgnoreCase)))
                {
                    failures.Add(new AssertFailure
                    {
                        Path = path + ".taskState",
                        Expected = want.TaskState,
                        Actual = states.Count == 0 ? "<empty>" : string.Join(",", states)
                    });
                }
            }

            if (!string.IsNullOrWhiteSpace(want.SameTaskIdAsStep))
            {
                if (!snapshot.Queries.TryGetValue(want.SameTaskIdAsStep, out var prior))
                {
                    failures.Add(new AssertFailure
                    {
                        Path = path + ".sameTaskIdAsStep",
                        Expected = $"stepId={want.SameTaskIdAsStep}",
                        Actual = "<missing capture>"
                    });
                }
                else
                {
                    var priorItems = InboxOrViewItems(prior);
                    var currentId = items.Count == 1 ? items[0].TaskId : null;
                    var priorId = priorItems.Count == 1 ? priorItems[0].TaskId : null;
                    if (string.IsNullOrWhiteSpace(currentId)
                        || string.IsNullOrWhiteSpace(priorId)
                        || !string.Equals(currentId, priorId, StringComparison.OrdinalIgnoreCase))
                    {
                        failures.Add(new AssertFailure
                        {
                            Path = path + ".sameTaskIdAsStep",
                            Expected = $"{want.SameTaskIdAsStep}:{priorId ?? "<none>"}",
                            Actual = currentId ?? $"count={items.Count}"
                        });
                    }
                }
            }

            if (want.IsLastTask is bool last && actual.IsLastTask != last)
            {
                failures.Add(new AssertFailure
                {
                    Path = path + ".isLastTask",
                    Expected = last.ToString(),
                    Actual = actual.IsLastTask?.ToString() ?? "<null>"
                });
            }

            AssertIdSet(path + ".nextActivityIds", want.NextActivityIds, actual.NextNodes.Select(x => x.ActivityId), failures);
            AssertIdSet(path + ".nextActivityNames", want.NextActivityNames, actual.NextNodes.Select(x => x.ActivityName), failures);
            AssertIdSet(path + ".nextDisabledActivityIds", want.NextDisabledActivityIds,
                actual.NextNodes.Where(x => x.Disabled).Select(x => x.ActivityId), failures);
            AssertIdSet(path + ".nextUserIds", want.NextUserIds,
                actual.NextNodes.SelectMany(x => x.UserIds), failures);
            if (want.ExcludesNextActivityIds is { Count: > 0 })
            {
                var actualIds = actual.NextNodes
                    .Select(x => x.ActivityId)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var id in want.ExcludesNextActivityIds)
                {
                    if (!actualIds.Contains(id))
                        continue;
                    failures.Add(new AssertFailure
                    {
                        Path = path + ".excludesNextActivityIds",
                        Expected = "absent " + id,
                        Actual = string.Join(",", actualIds)
                    });
                }
            }
            AssertIdSet(path + ".previousActivityIds", want.PreviousActivityIds, actual.PreviousNodes.Select(x => x.ActivityId), failures);

            if (want.HasGatewayPassed is bool gw && actual.HasGatewayPassed != gw)
            {
                failures.Add(new AssertFailure
                {
                    Path = path + ".hasGatewayPassed",
                    Expected = gw.ToString(),
                    Actual = actual.HasGatewayPassed?.ToString() ?? "<null>"
                });
            }
        }
    }

    static IReadOnlyList<QueryTaskItem> InboxOrViewItems(QueryCapture actual)
    {
        if (actual.TaskView is not null)
            return [actual.TaskView];
        return actual.Items;
    }

    static void AssertActorSet(
        string path,
        List<string>? keys,
        IReadOnlyList<QueryTaskItem> items,
        ScenarioSnapshot snapshot,
        List<AssertFailure> failures,
        bool mustContain)
    {
        if (keys is not { Count: > 0 })
            return;
        var users = items.Select(t => t.UserId ?? "")
            .Where(x => x.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var key in keys)
        {
            var userId = ResolveActorOrUser(key, snapshot);
            var hit = users.Contains(userId);
            if (mustContain == hit)
                continue;
            failures.Add(new AssertFailure
            {
                Path = path,
                Expected = mustContain ? $"{key}→{userId}" : $"exclude {key}→{userId}",
                Actual = users.Count == 0 ? "<empty>" : string.Join(",", users)
            });
        }
    }

    static void AssertIdSet(
        string path,
        List<string>? expected,
        IEnumerable<string?> actualValues,
        List<AssertFailure> failures)
    {
        if (expected is not { Count: > 0 })
            return;
        var actual = actualValues
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var id in expected)
        {
            if (actual.Contains(id))
                continue;
            failures.Add(new AssertFailure
            {
                Path = path,
                Expected = id,
                Actual = actual.Count == 0 ? "<empty>" : string.Join(",", actual)
            });
        }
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

    static bool StateEquals(string? expected, string? actual)
    {
        if (string.IsNullOrWhiteSpace(expected))
            return true;
        if (string.IsNullOrWhiteSpace(actual))
            return false;
        return string.Equals(expected.Trim(), actual.Trim(), StringComparison.OrdinalIgnoreCase);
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
        "terminated" => "terminated",
        "suspended" => "suspended",
        var x => x
    };

    static string NormalizeVerb(string s) => s.Trim().ToLowerInvariant() switch
    {
        "send_back" or "send-back" => "sendback",
        "run" or "approve" or "forward" => "forward",
        "resend" or "reversed" => "resend",
        var x => x
    };

    static string FormatStatus(string? name, int? code)
        => code is null ? (name ?? "<null>") : $"{name}({code})";
}
