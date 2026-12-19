using System;
using System.IO;
using sailflow.data;
using sailflow.result;
using sailflow.storage;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

public sealed class SetTaskReadP0Tests
{
    [Fact]
    public void Ownership_stranger_denied_for_SetTaskRead_code()
    {
        var result = WfExecutedResult.Default();
        var tv = new TaskViewEntity { TaskId = "t1", SignId = "owner" };
        Assert.False(TaskOwnershipGuard.TryAllowMineOrAdmin(
            sail: null,
            taskView: tv,
            userId: "other",
            adminOps: false,
            result,
            WfExceptionType.SetTaskRead_NotMine,
            "denied"));
        Assert.Equal(WfExceptionType.SetTaskRead_NotMine, result.ExceptionType);
    }

    [Fact]
    public void Ownership_mine_or_admin_allows()
    {
        var mine = WfExecutedResult.Default();
        Assert.True(TaskOwnershipGuard.TryAllowMineOrAdmin(
            sail: null,
            taskView: new TaskViewEntity { TaskId = "t1", SignId = "u1" },
            userId: "u1",
            adminOps: false,
            mine,
            WfExceptionType.SetTaskRead_NotMine,
            "denied"));

        var admin = WfExecutedResult.Default();
        Assert.True(TaskOwnershipGuard.TryAllowMineOrAdmin(
            sail: null,
            taskView: null,
            userId: "x",
            adminOps: true,
            admin,
            WfExceptionType.SetTaskRead_NotMine,
            "denied"));
    }

    [Fact]
    public void Exception_type_constants_exist()
    {
        Assert.Equal("SetTaskRead_NotMine", WfExceptionType.SetTaskRead_NotMine);
        Assert.Equal("SetTaskRead_NotTodo", WfExceptionType.SetTaskRead_NotTodo);
        Assert.Equal("SetTaskRead_ActivityNotRunnable", WfExceptionType.SetTaskRead_ActivityNotRunnable);
    }

    [Fact]
    public void ITaskStorage_declares_BeginReading()
    {
        var m = typeof(ITaskStorage).GetMethod("BeginReading");
        Assert.NotNull(m);
    }

    [Fact]
    public void SetTaskRead_source_uses_ownership_and_BeginReading()
    {
        var path = Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "runtime", "src", "Manager", "TaskManager.cs");
        var text = File.ReadAllText(path);
        var idx = text.IndexOf("public void SetTaskRead(", StringComparison.Ordinal);
        Assert.True(idx > 0, "SetTaskRead not found");
        var body = text.Substring(idx, Math.Min(2500, text.Length - idx));
        Assert.Contains("TaskOwnershipGuard.TryAllowMineOrAdmin", body);
        Assert.Contains("BeginReading", body);
        Assert.Contains("SetTaskRead_NotMine", body);
        Assert.Contains("SetTaskRead_NotTodo", body);
        Assert.DoesNotContain("SetTaskState(kit, task", body);
    }

    [Fact]
    public void Activity_Read_source_rejects_non_ready_running()
    {
        var path = Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "runtime", "src", "Manager", "ActivityInstanceManager.cs");
        var text = File.ReadAllText(path);
        var marker = "public void Read(SQLBuilder kit, string activityInstanceId,";
        var idx = text.IndexOf(marker, StringComparison.Ordinal);
        Assert.True(idx > 0, "Activity Read method not found");
        var body = text.Substring(idx, Math.Min(2200, text.Length - idx));
        Assert.Contains("ActivityStateEnum.Running", body);
        Assert.Contains("ActivityStateEnum.Ready", body);
        Assert.Contains("expectedCurrentState", body);
        Assert.Contains("SetTaskRead_ActivityNotRunnable", body);
        Assert.DoesNotContain("SetActivityState(kit, activityInstanceId, ActivityStateEnum.Running", body);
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
