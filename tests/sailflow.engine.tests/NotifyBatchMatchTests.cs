using sailflow.events;
using sailflow.hooks;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>批档注册过滤复用 FlowCapabilityMatch（与单条 Notifier 同语义）。</summary>
public sealed class NotifyBatchMatchTests
{
    [Fact]
    public void Batch_registration_requires_TaskKinds()
    {
        var reg = new BatchNotifierRegistration
        {
            Name = "bulk",
            TaskKinds = null,
            Match = HookMatch.All,
            Handler = new DelegateTaskNotifys("bulk", (_, _) => Task.FromResult(NotifyResult.Ok())),
        };

        Assert.True(reg.TaskKinds == null || reg.TaskKinds.Length == 0);
        Assert.False(WouldMatch(reg, TaskNotifyKind.Created));
    }

    [Fact]
    public void Batch_registration_matches_kind_and_process()
    {
        var reg = new BatchNotifierRegistration
        {
            Name = "bulk",
            TaskKinds = new[] { TaskNotifyKind.Created },
            Match = HookMatch.Whitelist,
            ProcessCodes = new[] { "leave" },
            Handler = new DelegateTaskNotifys("bulk", (_, _) => Task.FromResult(NotifyResult.Ok())),
        };

        Assert.True(WouldMatch(reg, TaskNotifyKind.Created, "leave"));
        Assert.False(WouldMatch(reg, TaskNotifyKind.Completed, "leave"));
        Assert.False(WouldMatch(reg, TaskNotifyKind.Created, "other"));
    }

    static bool WouldMatch(
        BatchNotifierRegistration notifier,
        TaskNotifyKind kind,
        string processCode = "leave")
    {
        if (notifier.TaskKinds == null || notifier.TaskKinds.Length == 0
            || !notifier.TaskKinds.Contains(kind))
            return false;

        return FlowCapabilityMatch.MatchesProcess(
                   notifier.Match,
                   notifier.ProcessCodes,
                   notifier.ProcessIds,
                   processCode,
                   processId: null)
               && FlowCapabilityMatch.MatchesActivity(notifier.ActivityCodes, activityCode: null);
    }
}
