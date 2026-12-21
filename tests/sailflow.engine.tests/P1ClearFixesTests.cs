using sailflow.data;
using sailflow.result;
using sailflow.storage;
using sailflow.utils;
using sailflow.xml;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>P1 明确项（N1/N2/N4/N5/N6/N7/N10）可单元断言切片。</summary>
public sealed class P1ClearFixesTests
{
    [Fact]
    public void IActivityInstanceStorage_EndState_exists()
    {
        Assert.NotNull(typeof(IActivityInstanceStorage).GetMethod("EndState"));
    }

    [Fact]
    public void AgreeTask_RefuseTask_removed_from_IWorkflowService()
    {
        var names = typeof(sailflow.service.IWorkflowService).GetMethods()
            .Select(m => m.Name)
            .ToHashSet(StringComparer.Ordinal);
        Assert.DoesNotContain("AgreeTask", names);
        Assert.DoesNotContain("RefuseTask", names);
    }

    [Fact]
    public void EntrustTask_ReplaceTask_removed_from_IWorkflowService_and_ITaskManager()
    {
        var svc = typeof(sailflow.service.IWorkflowService).GetMethods()
            .Select(m => m.Name)
            .ToHashSet(StringComparer.Ordinal);
        Assert.DoesNotContain("EntrustTask", svc);
        Assert.DoesNotContain("CancelEntrustedTask", svc);
        Assert.DoesNotContain("ReplaceTask", svc);

        var tm = typeof(ITaskManager).GetMethods()
            .Where(m => m.DeclaringType == typeof(ITaskManager))
            .Select(m => m.Name)
            .ToHashSet(StringComparer.Ordinal);
        Assert.DoesNotContain("Entrust", tm);
        Assert.DoesNotContain("CancelEntrustedTask", tm);
        Assert.DoesNotContain("Replace", tm);

        Assert.Contains("DelegateProcess", svc);
        Assert.Contains("TransferProcess", svc);
        Assert.Contains("ChangeAssigneeProcess", svc);
    }

    [Fact]
    public void IncreaseTokensHad_returns_int()
    {
        var m = typeof(IActivityInstanceManager).GetMethod("IncreaseTokensHad");
        Assert.NotNull(m);
        Assert.Equal(typeof(int), m!.ReturnType);
    }

    [Fact]
    public void Four_Join_mediators_use_IncreaseTokensHad_return_value()
    {
        var root = FindRepoRoot();
        foreach (var name in new[]
                 {
                     "NodeMediatorAndJoin.cs",
                     "NodeMediatorOrJoin.cs",
                     "NodeMediatorEOrJoin.cs",
                     "NodeMediatorAndJoinMI.cs"
                 })
        {
            var path = Path.Combine(
                root, "src", "core", "pure", "engine", "src", "Core", "Pattern", "Gateway", name);
            var text = File.ReadAllText(path);
            Assert.Contains("tokensHad = ", text);
            Assert.Contains("IncreaseTokensHad(", text);
            Assert.DoesNotContain("tokensHad = tokensHad + 1", text);
            Assert.DoesNotContain("tokensHad = (joinNode.TokensHad ?? 0) + 1", text);
        }
    }

    [Fact]
    public void CloseProxy_RemoveAssignees_TakeOn_use_CasEndOpenTask()
    {
        var path = Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "runtime", "src", "Manager", "TaskManager.cs");
        var text = File.ReadAllText(path);

        Assert.Contains("CloseProxyChainOpenTasks", text);
        // 三处旁关应 CasEnd 而非紧随 ApplyTaskEnd 后整行 Update
        Assert.Contains("TaskEndTypes.ProxyTaken", text);
        Assert.Contains("TaskEndTypes.Removed", text);
        Assert.Contains("TaskEndTypes.TakeOnTaken", text);

        var proxyIdx = text.IndexOf("TaskEndTypes.ProxyTaken", StringComparison.Ordinal);
        var proxySlice = text.Substring(proxyIdx, Math.Min(280, text.Length - proxyIdx));
        Assert.True(
            proxySlice.Contains("TryCasEndSideClose", StringComparison.Ordinal)
            || proxySlice.Contains("CasEndOpenTask", StringComparison.Ordinal));

        var takeOnIdx = text.IndexOf("TaskEndTypes.TakeOnTaken", StringComparison.Ordinal);
        var takeOnSlice = text.Substring(takeOnIdx, Math.Min(280, text.Length - takeOnIdx));
        Assert.True(
            takeOnSlice.Contains("TryCasEndSideClose", StringComparison.Ordinal)
            || takeOnSlice.Contains("CasEndOpenTask", StringComparison.Ordinal));

        // RemoveAssignees 循环内 Removed + CasEnd
        var removeMethod = text.IndexOf("public WfDataManagedResult RemoveAssignees", StringComparison.Ordinal);
        Assert.True(removeMethod > 0);
        var removeBody = text.Substring(removeMethod, Math.Min(2500, text.Length - removeMethod));
        Assert.True(
            removeBody.Contains("TryCasEndSideClose", StringComparison.Ordinal)
            || removeBody.Contains("CasEndOpenTask", StringComparison.Ordinal));
    }

    [Fact]
    public void ActivityInstanceManager_has_no_Agree_Refuse_Abstain_by_task()
    {
        var names = typeof(IActivityInstanceManager).GetMethods()
            .Where(m => m.DeclaringType == typeof(IActivityInstanceManager))
            .Select(m => m.Name)
            .ToHashSet(StringComparer.Ordinal);
        Assert.DoesNotContain("Agree", names);
        Assert.DoesNotContain("Refuse", names);
        Assert.DoesNotContain("Abstain", names);
        Assert.Contains("SetApprovalStatus", names);
    }

    [Fact]
    public void DefaultActivityInstanceStorage_EndState_predicates_open_states()
    {
        var path = Path.Combine(
            FindRepoRoot(),
            "src", "core", "ext", "data", "src", "Storage", "DefaultActivityInstanceStorage.cs");
        var text = File.ReadAllText(path);
        Assert.Contains("EndableOpenStates", text);
        Assert.Contains("ActivityStateEnum.Activated", text);

        var endIdx = text.IndexOf("public virtual int EndState(", StringComparison.Ordinal);
        Assert.True(endIdx > 0);
        var endBody = text.Substring(endIdx, Math.Min(1200, text.Length - endIdx));
        Assert.Contains("whereIn", endBody);
        Assert.Contains("EndableOpenStates", endBody);
    }

    [Fact]
    public void Resend_Revise_guard_null_taskView()
    {
        var path = Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "engine", "src", "Core", "Runtime", "RuntimeInstanceCreator.cs");
        var text = File.ReadAllText(path);

        var resendIdx = text.IndexOf("CreateRuntimeInstanceResend(FlowCommandContext context,", StringComparison.Ordinal);
        Assert.True(resendIdx > 0);
        var resendBody = text.Substring(resendIdx, Math.Min(2200, text.Length - resendIdx));
        Assert.Contains("if (taskView == null)", resendBody);

        var reviseIdx = text.IndexOf("CreateRuntimeInstanceRevise(FlowCommandContext context,", StringComparison.Ordinal);
        // kit overload is the second; find kit version
        reviseIdx = text.IndexOf(
            "CreateRuntimeInstanceRevise(FlowCommandContext context,\r\n            SQLBuilder kit",
            StringComparison.Ordinal);
        if (reviseIdx < 0)
            reviseIdx = text.IndexOf(
                "CreateRuntimeInstanceRevise(FlowCommandContext context,\n            SQLBuilder kit",
                StringComparison.Ordinal);
        Assert.True(reviseIdx > 0, "Revise kit overload not found");
        var reviseBody = text.Substring(reviseIdx, Math.Min(1800, text.Length - reviseIdx));
        Assert.Contains("if (taskView == null)", reviseBody);
    }

    [Fact]
    public void SignTogether_Passed_lifts_LinkContext_to_main()
    {
        var path = Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "engine", "src", "Core", "Pattern", "NodeMediatorMultiSignTogether.cs");
        var text = File.ReadAllText(path);
        Assert.Contains(
            "base.LinkContext.FromActivityInstance = mainActivityInstance;",
            text);
    }

    [Fact]
    public void Reverse_NotMineTask_reason_constant_exists()
    {
        Assert.Equal("Reverse_NotMineTask", WfExceptionType.Reverse_NotMineTask);
    }

    [Fact]
    public void XPDLHelper_IsWorkItem_excludes_auto_nodes()
    {
        Assert.True(XPDLHelper.IsWorkItem(ActivityTypeEnum.TaskNode));
        Assert.True(XPDLHelper.IsWorkItem(ActivityTypeEnum.MultiSignNode));
        Assert.False(XPDLHelper.IsWorkItem(ActivityTypeEnum.ServiceNode));
        Assert.False(XPDLHelper.IsWorkItem(ActivityTypeEnum.AIServiceNode));
        Assert.False(XPDLHelper.IsWorkItem(ActivityTypeEnum.ScriptNode));
        Assert.False(XPDLHelper.IsWorkItem(ActivityTypeEnum.EndNode));
    }

    [Fact]
    public void Reverse_walks_back_to_human_workitem_and_checks_ownership()
    {
        var path = Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "engine", "src", "Core", "Runtime", "RuntimeInstanceCreator.cs");
        var text = File.ReadAllText(path);

        var reverseIdx = text.IndexOf(
            "CreateRuntimeInstanceReverse(FlowCommandContext context,\r\n            SQLBuilder kit",
            StringComparison.Ordinal);
        if (reverseIdx < 0)
            reverseIdx = text.IndexOf(
                "CreateRuntimeInstanceReverse(FlowCommandContext context,\n            SQLBuilder kit",
                StringComparison.Ordinal);
        Assert.True(reverseIdx > 0, "Reverse kit overload not found");
        var reverseBody = text.Substring(reverseIdx, Math.Min(18000, text.Length - reverseIdx));

        Assert.Contains("ResolveLastHumanWorkItemBefore", reverseBody);
        Assert.Contains("TaskOwnershipGuard.TryAllowMineOrAdmin", reverseBody);
        Assert.Contains("WfExceptionType.Reverse_NotMineTask", reverseBody);
        Assert.Contains("skippedNonWorkItem", reverseBody);
        Assert.Contains("XPDLHelper.IsWorkItem", text);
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
