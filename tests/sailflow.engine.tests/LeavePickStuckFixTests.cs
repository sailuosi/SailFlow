using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using sailflow.assignee;
using sailflow.assignee.Builtin;
using sailflow.data;
using sailflow.run;
using sailflow.utils;
using sailflow.xml;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>审批空态 NULL 视为 Null：Collaborate 通过、单人 Pick 流出、实例锁超时释放。</summary>
public class LeavePickStuckFixTests
{
    [Theory]
    [InlineData(null)]
    [InlineData((short)0)]
    public void ApprovalStatusHelper_treats_null_and_zero_as_unset(short? status)
    {
        Assert.True(ApprovalStatusHelper.IsUnset(status));
        Assert.False(ApprovalStatusHelper.IsUnset((short)ApprovalStatusEnum.Agreed));
        Assert.False(ApprovalStatusHelper.IsUnset((short)ApprovalStatusEnum.Refused));
    }

    [Theory]
    [InlineData(null)]
    [InlineData((short)0)]
    public void Completed_host_seat_with_unset_ApprovalStatus_is_Agreed(short? approvalStatus)
    {
        var ai = new ActivityInstanceEntity
        {
            ActivityInstanceId = "ai-pick",
            ApprovalStatus = approvalStatus
        };
        var tasks = new List<TaskEntity>
        {
            new()
            {
                TaskId = "t-host",
                SignId = "zhangsan",
                ActivityInstanceId = "ai-pick",
                TaskState = (short)TaskStateEnum.Completed,
                Weight = 1m
            }
        };
        var map = new Dictionary<string, ActivityInstanceEntity>
        {
            ["ai-pick"] = ai
        };

        var seats = LeaveSeatProjector.FromTasks(tasks, map);
        Assert.Single(seats);
        Assert.True(seats[0].Agreed);
        Assert.False(seats[0].Refused);
        Assert.False(seats[0].ClosedOrCancelled);
    }

    [Fact]
    public void FromTasks_prefers_task_seat_over_shared_activity_status()
    {
        var ai = new ActivityInstanceEntity
        {
            ActivityInstanceId = "ai-flat",
            ApprovalStatus = (short)ApprovalStatusEnum.Refused
        };
        var tasks = new List<TaskEntity>
        {
            new()
            {
                TaskId = "t-a",
                SignId = "a",
                ActivityInstanceId = "ai-flat",
                TaskState = (short)TaskStateEnum.Completed,
                ApprovalStatus = (short)ApprovalStatusEnum.Refused,
                Weight = 1m
            },
            new()
            {
                TaskId = "t-b",
                SignId = "b",
                ActivityInstanceId = "ai-flat",
                TaskState = (short)TaskStateEnum.Completed,
                ApprovalStatus = (short)ApprovalStatusEnum.Agreed,
                Weight = 1m
            }
        };

        var seats = LeaveSeatProjector.FromTasks(
            tasks,
            new Dictionary<string, ActivityInstanceEntity> { ["ai-flat"] = ai });

        Assert.Equal(2, seats.Count);
        Assert.True(seats[0].Refused);
        Assert.False(seats[0].Agreed);
        Assert.True(seats[1].Agreed);
        Assert.False(seats[1].Refused);
    }

    [Fact]
    public void FromTasks_keeps_later_refuse_when_activity_already_agreed()
    {
        var ai = new ActivityInstanceEntity
        {
            ActivityInstanceId = "ai-flat",
            ApprovalStatus = (short)ApprovalStatusEnum.Agreed
        };
        var tasks = new List<TaskEntity>
        {
            new()
            {
                TaskId = "t-a",
                SignId = "a",
                ActivityInstanceId = "ai-flat",
                TaskState = (short)TaskStateEnum.Completed,
                ApprovalStatus = (short)ApprovalStatusEnum.Agreed,
                Weight = 1m
            },
            new()
            {
                TaskId = "t-b",
                SignId = "b",
                ActivityInstanceId = "ai-flat",
                TaskState = (short)TaskStateEnum.Completed,
                ApprovalStatus = (short)ApprovalStatusEnum.Refused,
                Weight = 1m
            }
        };

        var seats = LeaveSeatProjector.FromTasks(
            tasks,
            new Dictionary<string, ActivityInstanceEntity> { ["ai-flat"] = ai });

        Assert.True(seats[0].Agreed);
        Assert.True(seats[1].Refused);
        Assert.False(seats[1].Agreed);
    }

    [Fact]
    public void Collaborate_completeRate_1_passes_when_completed_host_ApprovalStatus_is_null()
    {
        var ai = new ActivityInstanceEntity
        {
            ActivityInstanceId = "ai-pick",
            LeaveJudgeType = "Collaborate",
            MergeType = (short)MergeTypeEnum.Parallel,
            ApprovalStatus = null
        };
        var tasks = new List<TaskEntity>
        {
            new()
            {
                TaskId = "t-host",
                SignId = "zhangsan",
                ActivityInstanceId = "ai-pick",
                TaskState = (short)TaskStateEnum.Completed,
                Weight = 1m
            }
        };
        var seats = LeaveSeatProjector.FromTasks(
            tasks,
            new Dictionary<string, ActivityInstanceEntity> { ["ai-pick"] = ai });

        var result = new CollaborateLeaveJudge().CanLeave(new LeaveJudgeContext
        {
            Config = ConfigPair.Create(
                "Collaborate",
                new Dictionary<string, object?> { ["completeRate"] = 1f }),
            Request = new LeaveInvokeRequest
            {
                MainActivityInstance = ai,
                ChildActivityInstances = Array.Empty<ActivityInstanceEntity>(),
                Seats = seats
            }
        });

        Assert.Equal(LeaveDecisions.Passed, result.Decision);
    }

    [Fact]
    public void Single_Pick_complete_continues_forward_only_after_leave_passed()
    {
        var root = FindRepoRoot();
        var taskMediator = File.ReadAllText(Path.Combine(
            root, "src", "core", "pure", "engine", "src", "Core", "Pattern", "NodeMediatorTask.cs"));
        Assert.Contains("ApplySeatApprovalBeforeLeave", taskMediator);
        Assert.Contains("EvaluateLeaveOnActivity", taskMediator);
        Assert.Contains("CompleteActivityInstance", taskMediator);
        Assert.Contains("if (canContinueForwardCurrentNode)", taskMediator);
        Assert.Contains("ContinueForwardCurrentNode", taskMediator);

        var leaveIdx = taskMediator.IndexOf("EvaluateLeaveOnActivity", StringComparison.Ordinal);
        var completeAiIdx = taskMediator.IndexOf("CompleteActivityInstance(from.ActivityInstanceId", StringComparison.Ordinal);
        var waitingIdx = taskMediator.IndexOf("WaitingForCompletedMore", StringComparison.Ordinal);
        Assert.True(leaveIdx > 0 && completeAiIdx > leaveIdx);
        Assert.True(waitingIdx > leaveIdx && waitingIdx < completeAiIdx);

        var manager = File.ReadAllText(Path.Combine(
            root, "src", "core", "pure", "runtime", "src", "Manager", "ActivityInstanceManager.cs"));
        Assert.Contains("instance.ApprovalStatus = (short)ApprovalStatusEnum.Null;", manager);
        Assert.Contains("ApprovalStatusHelper.IsUnset(activityInstance.ApprovalStatus)", manager);

        var apply = File.ReadAllText(Path.Combine(
            root, "src", "core", "pure", "engine", "src", "Core", "Pattern", "NodeMediator.cs"));
        Assert.Contains("ApprovalStatusHelper.IsUnset(from.ApprovalStatus)", apply);
    }

    [Fact]
    public void CommitOnSuccess_releases_lock_when_beginTransaction_fails()
    {
        var path = Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "engine", "src", "Service", "WorkflowService.ProcessExecution.cs");
        var text = File.ReadAllText(path);
        Assert.Contains("kit?.Dispose();", text);
        Assert.Contains("lease?.Dispose();", text);
        var sync = text.IndexOf("private WfExecutedResult CommitOnSuccess(", StringComparison.Ordinal);
        var async = text.IndexOf("private async Task<WfExecutedResult> CommitOnSuccessAsync(", StringComparison.Ordinal);
        Assert.True(sync >= 0 && async > sync);
        var syncBody = text.Substring(sync, async - sync);
        var tryIdx = syncBody.IndexOf("try", StringComparison.Ordinal);
        var acquireIdx = syncBody.IndexOf("InstanceExecutionLock.Acquire", StringComparison.Ordinal);
        var beginIdx = syncBody.IndexOf("kit.beginTransaction()", StringComparison.Ordinal);
        var finallyIdx = syncBody.IndexOf("finally", StringComparison.Ordinal);
        Assert.True(tryIdx >= 0 && acquireIdx > tryIdx);
        Assert.True(beginIdx > acquireIdx);
        Assert.True(finallyIdx > beginIdx);
        Assert.Contains("kit?.Dispose();", syncBody);
        Assert.Contains("lease?.Dispose();", syncBody);
    }

    [Fact]
    public void Acquire_times_out_when_held_by_another_thread()
    {
        var key = "lock-timeout-" + Guid.NewGuid().ToString("N");
        using var held = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        var holder = Task.Run(() =>
        {
            using var lease = InstanceExecutionLock.Acquire(key, TimeSpan.FromSeconds(5));
            held.Set();
            release.Wait(TimeSpan.FromSeconds(5));
        });
        Assert.True(held.Wait(TimeSpan.FromSeconds(2)));
        try
        {
            var ex = Assert.Throws<TimeoutException>(() =>
                InstanceExecutionLock.Acquire(key, TimeSpan.FromMilliseconds(200)));
            Assert.Contains(key, ex.Message);
        }
        finally
        {
            release.Set();
            Assert.True(holder.Wait(TimeSpan.FromSeconds(2)));
        }
    }

    [Fact]
    public async Task AcquireAsync_times_out_when_held_by_another_thread()
    {
        var key = "lock-timeout-async-" + Guid.NewGuid().ToString("N");
        using var held = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        var holder = Task.Run(() =>
        {
            using var lease = InstanceExecutionLock.Acquire(key, TimeSpan.FromSeconds(5));
            held.Set();
            release.Wait(TimeSpan.FromSeconds(5));
        });
        Assert.True(held.Wait(TimeSpan.FromSeconds(2)));
        try
        {
            var ex = await Assert.ThrowsAsync<TimeoutException>(() =>
                InstanceExecutionLock.AcquireAsync(key, TimeSpan.FromMilliseconds(200)));
            Assert.Contains(key, ex.Message);
        }
        finally
        {
            release.Set();
            Assert.True(holder.Wait(TimeSpan.FromSeconds(2)));
        }
    }

    [Fact]
    public void Dispose_from_another_thread_still_releases_lock()
    {
        var key = "lock-xthread-" + Guid.NewGuid().ToString("N");
        IDisposable lease = null;
        var holder = new Thread(() =>
        {
            lease = InstanceExecutionLock.Acquire(key, TimeSpan.FromSeconds(2));
        });
        holder.Start();
        Assert.True(holder.Join(TimeSpan.FromSeconds(2)));
        Assert.NotNull(lease);
        lease.Dispose();
        using var again = InstanceExecutionLock.Acquire(key, TimeSpan.FromMilliseconds(400));
        Assert.NotNull(again);
    }

    [Fact]
    public async Task AcquireAsync_dispose_allows_reacquire()
    {
        var key = "lock-async-release-" + Guid.NewGuid().ToString("N");
        var lease = await InstanceExecutionLock.AcquireAsync(key, TimeSpan.FromSeconds(2))
            .ConfigureAwait(false);
        await Task.Yield();
        lease.Dispose();
        using var again = InstanceExecutionLock.Acquire(key, TimeSpan.FromMilliseconds(400));
        Assert.NotNull(again);
    }

    [Fact]
    public void Oa_terminate_and_alert_job_elevate_AdminOps()
    {
        var root = FindRepoRoot();
        var runtime = File.ReadAllText(Path.Combine(
            root, "samples", "demos", "oa", "backend", "sailflow", "src", "common", "runtime",
            "Controller", "Wf2XmlController.Runtime.cs"));
        var terminateIdx = runtime.IndexOf("public ResponseResult TerminateProcess(", StringComparison.Ordinal);
        Assert.True(terminateIdx > 0);
        var terminateBody = runtime.Substring(terminateIdx, Math.Min(900, runtime.Length - terminateIdx));
        Assert.Contains("RequireSensitiveOp", terminateBody);
        Assert.Contains("EnrichAdminRunner(context)", terminateBody);
        Assert.Contains("context.ElevateAdminOps();", runtime);

        var job = File.ReadAllText(Path.Combine(
            root, "samples", "demos", "oa", "backend", "sailflow", "src", "common", "core", "Timeout",
            "SailProcessAlertJobWorker.cs"));
        Assert.Contains("using var kit = sail.UseRunSQL();", job);
        Assert.Contains("ctx.ElevateAdminOps();", job);
    }

    static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "core", "pure", "engine");
            if (Directory.Exists(candidate))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Cannot locate sailflow repo root from " + AppContext.BaseDirectory);
    }
}
