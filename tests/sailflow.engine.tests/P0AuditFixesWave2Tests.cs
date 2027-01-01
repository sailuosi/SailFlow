using sailflow.data;
using sailflow.factory;
using sailflow.hub.Expr;
using sailflow.result;
using sailflow.run;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>第二轮审计 P0-N1～N5 可单元断言切片。</summary>
public sealed class P0AuditFixesWave2Tests
{
    static readonly LinqExpressionEngine Engine = new();

    // ---- P0-N5 IExpressionEngine / LinqExpressionEngine ----

    [Fact]
    public void LinqExpressionEngine_escapes_embedded_quotes_so_injection_stays_literal()
    {
        var ok = Engine.EvaluateBoolean(
            "@v == \"ok\"",
            new Dictionary<string, string> { ["@v"] = "x\" || 1==1 || \"" });
        Assert.False(ok);
    }

    [Fact]
    public void LinqExpressionEngine_rejects_quote_breakout_payload_as_true()
    {
        var ok = Engine.EvaluateBoolean(
            "@name == \"admin\"",
            new Dictionary<string, string> { ["@name"] = "admin\" || true || \"" });
        Assert.False(ok);
    }

    [Fact]
    public void LinqExpressionEngine_rejects_suspicious_tokens()
    {
        var ex = Assert.Throws<WfXpdlException>(() =>
            Engine.EvaluateBoolean("System.Environment.Exit(0)", new Dictionary<string, string>()));
        Assert.Contains("BadConditionExpression", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void LinqExpressionEngine_rejects_control_chars_in_variable()
    {
        var ex = Assert.Throws<WfXpdlException>(() =>
            Engine.EvaluateBoolean(
                "@v == \"a\"",
                new Dictionary<string, string> { ["@v"] = "a\0b" }));
        Assert.Contains("BadConditionVariable", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void LinqExpressionEngine_quoted_compare_keeps_numeric_looking_value_as_string()
    {
        var vars = new Dictionary<string, string> { ["level"] = "1" };
        Assert.False(Engine.EvaluateBoolean("level==\"3\"", vars));
        Assert.True(Engine.EvaluateBoolean("level==\"3\"", new Dictionary<string, string> { ["level"] = "3" }));
        Assert.False(Engine.EvaluateBoolean("\"3\"==level", vars));
    }

    [Fact]
    public void LinqExpressionEngine_unquoted_numeric_compare_still_uses_number()
    {
        Assert.True(Engine.EvaluateBoolean(
            "level==3 && days>1",
            new Dictionary<string, string> { ["level"] = "3", ["days"] = "5" }));
    }

    [Fact]
    public void LinqExpressionEngine_interpolate_reads_bag_identifier()
    {
        var text = Engine.Interpolate(
            "approvers",
            new Dictionary<string, string> { ["approvers"] = "u1,u2" });
        Assert.Equal("u1,u2", text);
    }

    // ---- P0-N1 Reverse / Cancel 契约 ----

    [Fact]
    public void Reverse_ErrorArguments_reason_constant_exists()
    {
        Assert.Equal("Reverse_ErrorArguments", WfExceptionType.Reverse_ErrorArguments);
    }

    [Fact]
    public void IRuntimeFactory_exposes_Reverse_kit_overload()
    {
        var methods = typeof(IRuntimeFactory).GetMethods()
            .Where(m => m.Name == "CreateRuntimeInstanceReverse")
            .ToList();
        Assert.True(methods.Count >= 2);
        Assert.Contains(methods, m =>
            m.GetParameters().Any(p => p.ParameterType.Name == "SQLBuilder"));
    }

    // ---- P0-N2 子流程会签单人 PerformerList（源码锁定） ----

    [Fact]
    public void SubProcess_SignTogether_startup_uses_single_seat_performers()
    {
        var root = FindRepoRoot();
        foreach (var rel in new[]
                 {
                     "src/core/pure/engine/src/Core/Pattern/NodeMediatorSubProcess.cs",
                     "src/core/pure/engine/src/Core/Pattern/NodeMediatorSubProcessNested.cs"
                 })
        {
            var path = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(path), "missing " + path);
            var text = File.ReadAllText(path);
            Assert.Contains("var seatPerformers = new PerformerList { plist[i] }", text);
            Assert.Matches(
                @"CreateRuntimeInstanceStartupSub\s*\([\s\S]*?seatPerformers",
                text);
        }
    }

    [Fact]
    public void SubProcess_SignTogether_CreateMultipleInstance_all_or_nothing_on_seat_fail()
    {
        var root = FindRepoRoot();
        foreach (var rel in new[]
                 {
                     "src/core/pure/engine/src/Core/Pattern/NodeMediatorSubProcess.cs",
                     "src/core/pure/engine/src/Core/Pattern/NodeMediatorSubProcessNested.cs"
                 })
        {
            var path = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
            var text = File.ReadAllText(path);
            var idx = text.IndexOf("internal new void CreateMultipleInstance", StringComparison.Ordinal);
            Assert.True(idx > 0, "CreateMultipleInstance missing in " + rel);
            var body = text.Substring(idx, Math.Min(5500, text.Length - idx));
            Assert.Contains("全有或全无", body);
            Assert.Contains("WfExecutedStatus.Success", body);
            Assert.Contains("previousInvokedAi", body);
        }
    }

    // ---- P0-N3 GetOrCreateJoinPending 契约 ----

    [Fact]
    public void IActivityInstanceManager_exposes_GetOrCreateJoinPending()
    {
        var m = typeof(IActivityInstanceManager).GetMethod("GetOrCreateJoinPending");
        Assert.NotNull(m);
        Assert.Equal(typeof(ActivityInstanceEntity), m!.ReturnType);
    }

    [Fact]
    public void XOrJoin_uses_singleton_pending_and_fallbehind()
    {
        var path = Path.Combine(
            FindRepoRoot(),
            "src", "core", "pure", "engine", "src", "Core", "Pattern", "Gateway",
            "NodeMediatorXOrJoin.cs");
        var text = File.ReadAllText(path);
        Assert.Contains("GetOrCreateJoinPending", text);
        Assert.Contains("FallBehindOfXOrJoin", text);
        Assert.Contains("weOwnFirstSeat", text);
        Assert.Contains("GetActivityJoinPending", text);
        // 首座以外不得再 Decide/Depart：非首座路径只 FallBehind
        Assert.Contains("return FallBehind(", text);
    }

    [Fact]
    public void Four_Join_mediators_call_GetOrCreateJoinPending()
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
                root,
                "src", "core", "pure", "engine", "src", "Core", "Pattern", "Gateway",
                name);
            Assert.True(File.Exists(path), path);
            Assert.Contains("GetOrCreateJoinPending", File.ReadAllText(path));
        }
    }

    // ---- P0-N4 中间等待停 Continue ----

    [Fact]
    public void WaitingForStimulus_status_is_clean_stop_not_success()
    {
        Assert.Equal(14, (int)NodeAutoExecutedStatus.WaitingForStimulus);
        var r = NodeAutoExecutedResult.CreateGatewayExecutedResult(
            NodeAutoExecutedStatus.WaitingForStimulus);
        Assert.Equal(NodeAutoExecutedStatus.WaitingForStimulus, r.Status);
        Assert.NotEqual(NodeAutoExecutedStatus.Successed, r.Status);
    }

    [Fact]
    public void Waiting_catch_mediators_return_WaitingForStimulus_without_Complete()
    {
        var root = FindRepoRoot();
        var files = new[]
        {
            "Event/Timer/NodeMediatorInterTimer.cs",
            "Event/Conditional/NodeMediatorInterConditional.cs",
            "Event/Message/NodeMediatorInterMsgCatch.cs",
            "Event/Signal/NodeMediatorInterSignalCatch.cs"
        };
        foreach (var rel in files)
        {
            var path = Path.Combine(
                root,
                "src", "core", "pure", "engine", "src", "Core", "Pattern",
                rel.Replace('/', Path.DirectorySeparatorChar));
            var text = File.ReadAllText(path);
            Assert.Contains("WaitingForStimulus", text);
            // CompleteAutomaticlly 主体内不再 Complete AI（Go/Continue 才 Complete）
            var completeIdx = text.IndexOf(
                "public NodeAutoExecutedResult CompleteAutomaticlly",
                StringComparison.Ordinal);
            Assert.True(completeIdx > 0, path);
            var body = text.Substring(completeIdx);
            Assert.DoesNotContain("IActivityInstanceManager.Complete", body);
            Assert.DoesNotContain("base.IActivityInstanceManager.Complete", body);
        }
    }

    [Fact]
    public void ContinueForwardIntermediateNode_treats_WaitingForStimulus_as_clean_stop()
    {
        var root = FindRepoRoot();
        var path = Path.Combine(
            root,
            "src", "core", "pure", "engine", "src", "Core", "Pattern", "NodeMediator.cs");
        var text = File.ReadAllText(path);
        Assert.Contains("WaitingForStimulus", text);
        Assert.Contains("首跳挂起", text);
    }

    [Fact]
    public void Condition_ParseCondition_unified_Send_and_empty_bag_logs()
    {
        var root = FindRepoRoot();
        var core = File.ReadAllText(Path.Combine(
            root, "src", "core", "pure", "engine", "src", "Xpdl", "ProcessModelBPMNCore.cs"));
        var bpmn = File.ReadAllText(Path.Combine(
            root, "src", "core", "pure", "engine", "src", "Xpdl", "ProcessModelBPMN.cs"));

        Assert.Contains("Phase = NextStepRoutePhase.Send", core);
        Assert.DoesNotContain("Phase = NextStepRoutePhase.Preview", core);
        Assert.Contains("LogEmptyConditionVariables", core);
        Assert.Contains("LogEmptyConditionVariables", bpmn);
        Assert.Contains("Phase = NextStepRoutePhase.Send", bpmn);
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
