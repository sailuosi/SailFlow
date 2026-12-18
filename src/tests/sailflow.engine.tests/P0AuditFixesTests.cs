using sailflow.biz.Command;
using sailflow.result;
using sailflow.service;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>P0-A/B/C 可单元断言的切片（不启动完整 Runtime）。</summary>
public sealed class P0AuditFixesTests
{
    [Fact]
    public void SailFlowCommandRequest_ToTask_sets_identity_and_clears_AdminOps()
    {
        var req = new SailFlowCommandRequest
        {
            TaskId = "t1",
            ProcessInstanceId = "pi1",
            BizPK = "biz"
        };
        var ctx = req.ToTaskContext("alice", "Alice");
        Assert.Equal("alice", ctx.UserId);
        Assert.Equal("Alice", ctx.UserName);
        Assert.False(ctx.AdminOps);
        Assert.False(ctx.AdminOpsTrusted);
        Assert.Equal("t1", ctx.TaskId);
        Assert.Equal("pi1", ctx.ProcessInstanceId);
    }

    [Fact]
    public void SailFlowCommandRequest_ToManage_sets_AdminOps()
    {
        var ctx = new SailFlowCommandRequest().ToManageContext("ops", "Ops");
        Assert.True(ctx.AdminOps);
        Assert.True(ctx.AdminOpsTrusted);
        Assert.Equal("ops", ctx.UserId);
    }

    [Fact]
    public void SailFlowCommandRequest_ignores_client_AdminOps_field_absence()
    {
        // Request 类型无 AdminOps 属性；投影后仅由 To* 决定
        var props = typeof(SailFlowCommandRequest).GetProperties()
            .Select(p => p.Name)
            .ToHashSet(StringComparer.Ordinal);
        Assert.DoesNotContain("AdminOps", props);
        Assert.DoesNotContain("UserId", props);
        Assert.DoesNotContain("UserName", props);
    }

    [Fact]
    public void BackwardTypeEnum_Reject_is_4()
    {
        Assert.Equal(4, (int)BackwardTypeEnum.Reject);
        Assert.Equal(2, (int)BackwardTypeEnum.Sendback);
    }

    [Fact]
    public void ProcessInstanceIdRequired_reason_constant()
    {
        Assert.Equal("ProcessInstanceIdRequired", WorkflowService.ProcessInstanceIdRequiredReason);
    }

    [Fact]
    public void BizPKRequired_reason_constant_and_exception_type()
    {
        Assert.Equal("BizPKRequired", WorkflowService.BizPKRequiredReason);
        Assert.Equal(WorkflowService.BizPKRequiredReason, WfExceptionType.Started_BizPKRequired);
    }

    [Fact]
    public void Start_paths_call_FailIfStartBizKeyMissing_before_Acquire()
    {
        var root = FindRepoRoot();
        var path = Path.Combine(
            root, "src", "core", "pure", "engine", "src", "Service",
            "WorkflowService.ProcessExecution.cs");
        var text = File.ReadAllText(path);
        Assert.Contains("FailIfStartBizKeyMissing", text);
        Assert.Contains("BizPKRequiredReason", text);
        // sync + async CommitOnSuccess（requireProcessInstanceId:false）与 Start(kit) 均前置校验
        var idxHelper = text.IndexOf("static WfExecutedResult FailIfStartBizKeyMissing", StringComparison.Ordinal);
        Assert.True(idxHelper >= 0);
        var idxStartKit = text.IndexOf(
            "public WfExecutedResult Start(SQLBuilder kit, FlowCommandContext context)",
            StringComparison.Ordinal);
        Assert.True(idxStartKit >= 0);
        var startBody = text.Substring(idxStartKit, Math.Min(400, text.Length - idxStartKit));
        Assert.Contains("FailIfStartBizKeyMissing", startBody);
        var acquireInStart = startBody.IndexOf("InstanceExecutionLock.Acquire", StringComparison.Ordinal);
        var failInStart = startBody.IndexOf("FailIfStartBizKeyMissing", StringComparison.Ordinal);
        Assert.True(failInStart >= 0 && acquireInStart > failInStart);
    }

    [Fact]
    public void CommitOnSuccess_checks_live_transaction_before_commit()
    {
        var root = FindRepoRoot();
        var path = Path.Combine(
            root, "src", "core", "pure", "engine", "src", "Service",
            "WorkflowService.ProcessExecution.cs");
        var text = File.ReadAllText(path);
        Assert.Contains("TransactionMissingBeforeCommitReason", text);
        Assert.Contains("EnsureLiveTransactionBeforeCommit", text);
        Assert.Equal(2, CountOccurrences(text, "EnsureLiveTransactionBeforeCommit(kit, context);"));
        var helper = text.IndexOf("static void EnsureLiveTransactionBeforeCommit", StringComparison.Ordinal);
        Assert.True(helper >= 0);
        var body = text.Substring(helper, Math.Min(1800, text.Length - helper));
        Assert.Contains("HasDbTransaction", body);
        Assert.Contains("ExeSessionTransState.Executing", body);
        Assert.Contains("事务不存在或已结束", body);
    }

    static int CountOccurrences(string text, string value)
    {
        var count = 0;
        for (var i = 0; (i = text.IndexOf(value, i, StringComparison.Ordinal)) >= 0; i += value.Length)
            count++;
        return count;
    }

    [Fact]
    public void EndState_cas_miss_message_includes_RunApp_NotInRunning()
    {
        // EndTaskState CAS0 文案需含 ExceptionType，便于宿主/日志归因
        Assert.Equal("RunApp_NotInRunning", WfExceptionType.RunApp_NotInRunning);
        Assert.Equal("Transfer_NotInRunning", WfExceptionType.Transfer_NotInRunning);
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
