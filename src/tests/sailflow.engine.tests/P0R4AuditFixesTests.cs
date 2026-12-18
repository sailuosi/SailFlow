using System.IO;
using sailflow.data;
using sailflow.result;
using sailflow.utils;
using sailflow.xml;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>第 4 轮确定项：办理闸、属主、Discard/子流程/邮件等源码锁定与可单测切片。</summary>
public sealed class P0R4AuditFixesTests
{
    [Fact]
    public void HandleCommandGuard_rejects_envelope_pi_mismatch()
    {
        var result = WfExecutedResult.Default();
        var ok = HandleCommandGuard.TryMatchProcessInstance(
            sail: null,
            new FlowCommandContext { ProcessInstanceId = "pi-a" },
            "pi-b",
            result);
        Assert.False(ok);
        Assert.Equal(HandleCommandGuard.ProcessInstanceMismatch, result.ExceptionType);
    }

    [Fact]
    public void HandleCommandGuard_allows_matching_pi()
    {
        var result = WfExecutedResult.Default();
        Assert.True(HandleCommandGuard.TryMatchProcessInstance(
            sail: null,
            new FlowCommandContext { ProcessInstanceId = "pi-a" },
            "pi-a",
            result));
    }

    [Fact]
    public void HandleCommandGuard_rejects_closed_task()
    {
        var result = WfExecutedResult.Default();
        Assert.False(HandleCommandGuard.TryRequireOpenTask(
            sail: null,
            new TaskViewEntity { TaskId = "t1", TaskState = (short)TaskStateEnum.Completed },
            result));
        Assert.Equal(HandleCommandGuard.TaskNotOpen, result.ExceptionType);
    }

    [Fact]
    public void HandleCommandGuard_allows_waiting_task()
    {
        var result = WfExecutedResult.Default();
        Assert.True(HandleCommandGuard.TryRequireOpenTask(
            sail: null,
            new TaskViewEntity { TaskId = "t1", TaskState = (short)TaskStateEnum.Waiting },
            result));
    }

    [Fact]
    public void AssigneeLane_and_Manager_gate_change_urge_add_remove()
    {
        var root = FindRepoRoot();
        var lane = File.ReadAllText(Path.Combine(
            root, "src", "core", "pure", "engine", "src", "Lanes", "Assignee", "AssigneeLaneBase.cs"));
        Assert.Contains("HandleCommandGuard.TryAllowHandle", lane);
        Assert.Contains("TryAllowAssigneeActor", lane);
        Assert.Contains("ChangeAssignee requires AdminOps", lane);
        Assert.Contains("FlowOperation.Urge", lane);

        var mgr = File.ReadAllText(Path.Combine(
            root, "src", "core", "pure", "runtime", "src", "Manager", "TaskManager.cs"));
        Assert.Contains("TryAllowMineOrAdminTask", mgr);
        Assert.Contains("TryAllowUrgeActor", mgr);
        Assert.Contains("taskmanager.changeassignee.notMine.warn", mgr);
        Assert.Contains("context?.AdminOps != true", mgr);
    }

    [Fact]
    public void Resend_Revise_require_owner_and_open_task()
    {
        var text = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "engine", "src", "Core", "Runtime", "RuntimeInstanceCreator.cs"));
        var resend = SliceAfter(text, "CreateRuntimeInstanceResend(FlowCommandContext context,\r\n            SQLBuilder kit");
        if (resend.Length < 80)
            resend = SliceAfter(text, "CreateRuntimeInstanceResend(FlowCommandContext context,");
        Assert.Contains("TaskOwnershipGuard.TryAllowMineOrAdmin", resend);
        Assert.Contains("CheckTaskStateInRunningState", resend);

        var reviseIdx = text.IndexOf("CreateRuntimeInstanceRevise(FlowCommandContext context,", StringComparison.Ordinal);
        Assert.True(reviseIdx > 0);
        var revise = text.Substring(reviseIdx, Math.Min(2800, text.Length - reviseIdx));
        Assert.Contains("TaskOwnershipGuard.TryAllowMineOrAdmin", revise);
        Assert.Contains("CheckTaskStateInRunningState", revise);
    }

    [Fact]
    public void Jump_requires_AdminOps()
    {
        var text = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "engine", "src", "Core", "Runtime", "RuntimeInstanceCreator.cs"));
        Assert.Contains("Jump requires AdminOps.", text);
        var idx = text.IndexOf("CreateRuntimeInstanceJump(FlowCommandContext context,", StringComparison.Ordinal);
        var body = text.Substring(idx, Math.Min(1600, text.Length - idx));
        Assert.Contains("context.AdminOps != true", body);
    }

    [Fact]
    public void Discard_writes_current_process_instance_and_cascades()
    {
        var text = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "runtime", "src", "Manager", "ProcessInstanceManager.cs"));
        var idx = text.IndexOf("public void Discard(SQLBuilder kit, FlowCommandContext context)", StringComparison.Ordinal);
        Assert.True(idx > 0);
        var body = text.Substring(idx, Math.Min(2200, text.Length - idx));
        Assert.Contains("context.ProcessInstanceId", body);
        Assert.Contains("GetById(kit, context.ProcessInstanceId.Trim())", body);
        Assert.DoesNotContain("DiscardByVersion", body);
        Assert.Contains("CascadeCloseOpenWork", body);
        Assert.Contains("if (n <= 0)", body);
    }

    [Fact]
    public void Form_field_permission_keeps_FormId()
    {
        var text = File.ReadAllText(Path.Combine(
            FindRepoRoot(), "src", "core", "ext", "form", "src", "FormService.cs"));
        Assert.DoesNotContain("entity.FormId = info.ProcessDefId", text);
        Assert.Contains("entity.FormId = info.FormId", text);
        Assert.Contains("Form not found:", text);
    }

    [Fact]
    public void SetTaskEMailSent_updates_only_mail_flag()
    {
        var text = File.ReadAllText(Path.Combine(
            FindRepoRoot(), "src", "biz", "query", "src", "WorkflowQueryService.cs"));
        var idx = text.IndexOf("public bool SetTaskEMailSent", StringComparison.Ordinal);
        Assert.True(idx > 0);
        var body = text.Substring(idx, Math.Min(900, text.Length - idx));
        Assert.Contains("IsEMailSent", body);
        Assert.DoesNotContain("task.IsEMailSent =", body);
        Assert.Contains("TaskId = task.TaskId", body);
    }

    [Fact]
    public void SubProcess_lookup_uses_invoked_activity_instance()
    {
        var creator = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "engine", "src", "Core", "Runtime", "RuntimeInstanceCreator.cs"));
        Assert.Contains("GetOpenSubProcessByInvoked", creator);
        Assert.Contains("InvokedActInstanceId", File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src", "core", "ext", "data", "src", "Storage", "DefaultProcessInstanceStorage.cs")));

        var storage = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "engine", "src", "Storage", "IProcessInstanceStorage.cs"));
        Assert.Contains("ListOpenSubProcessByInvoked", storage);
    }

    [Fact]
    public void SubProcess_startup_failure_throws_for_rollback()
    {
        var nested = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "engine", "src", "Core", "Pattern", "NodeMediatorSubProcessNested.cs"));
        var refer = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "engine", "src", "Core", "Pattern", "NodeMediatorSubProcess.cs"));
        Assert.Contains("EnsureSubProcessStartupNotFailed", nested);
        Assert.Contains("EnsureSubProcessStartupSucceeded", nested);
        Assert.Contains("EnsureSubProcessStartupNotFailed", refer);
        Assert.Contains("EnsureSubProcessStartupSucceeded", refer);
        Assert.Contains("subContext.Conditions", nested);
        Assert.Contains("subContext.Conditions", refer);
    }

    [Fact]
    public void ExpressionParser_replace_respects_identifier_boundary()
    {
        var replaced = ExpressionParser.ReplaceParameterToValue(
            "days > 1 && daysMax > 2",
            new Dictionary<string, string>
            {
                ["days"] = "3",
                ["daysMax"] = "9"
            });
        Assert.Contains("3", replaced);
        Assert.Contains("9", replaced);
        Assert.DoesNotContain("days", replaced);
        Assert.DoesNotContain("3Max", replaced);
    }

    [Fact]
    public void Transition_handle_gate_requires_running_and_open_task()
    {
        var text = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "engine", "src", "Lanes", "Transition", "TransitionLaneBase.cs"));
        Assert.Contains("RequireHandleInstanceGate", text);
        Assert.Contains("HandleCommandGuard.TryAllowHandle", text);
        Assert.Contains("RequireOpenTask", text);
    }

    [Fact]
    public void Archive_rechecks_before_delete_and_locks_pi()
    {
        var text = File.ReadAllText(Path.Combine(
            FindRepoRoot(),
            "src", "core", "ext", "data", "src", "Lifecycle", "ProcessArchiveService.cs"));
        Assert.Contains("InstanceExecutionLock.Acquire(\"pi:\"", text);
        Assert.Contains("RecheckThenDeleteHot", text);
        Assert.Contains("ArchiveRowCopier.DeleteById", text);
    }

    static string SliceAfter(string text, string marker)
    {
        var idx = text.IndexOf(marker, StringComparison.Ordinal);
        if (idx < 0)
            return string.Empty;
        return text.Substring(idx, Math.Min(2200, text.Length - idx));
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
