using System.Collections.Generic;
using System.Linq;
using sailflow.biz.Approval;
using sailflow.biz.Hosting;
using sailflow.events;
using sailflow.hosting;
using sailflow.hooks;
using Xunit;

namespace sailflow.engine.tests;

public sealed class SailApprovalBusinessRegistryTests
{
    [Fact]
    public void Duplicate_BizChannel_throws()
    {
        var a = new StubBusiness("Leave");
        var b = new StubBusiness("leave");
        var ex = Assert.Throws<InvalidOperationException>(() =>
            new SailApprovalBusinessRegistry(new ISailApprovalBusiness[] { a, b }));
        Assert.Contains("Duplicate", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void OnFinish_skipped_when_process_state_unreadable()
    {
        var handler = new ThrowingFinishBusiness();
        var hook = new SailApprovalBusinessLifecycleHook(new[] { handler });
        hook.Handle(new FlowHookContext
        {
            BizChannel = handler.BizChannel,
            BizPK = "pk1",
            EventType = EventFireTypeEnum.OnProcessCompleted
        });
        Assert.False(handler.FinishCalled);
    }

    [Fact]
    public void useApprovalBusiness_default_MatchAll_and_lifecycle_events()
    {
        var client = new SailClient();
        client.useApprovalBusiness(new[] { new StubBusiness("demo") });

        var hook = Assert.Single(
            client.Capabilities.Hooks,
            h => h.Name == SailApprovalBusinessLifecycleHook.HookName);
        Assert.Equal(HookMatch.All, hook.Match);
        Assert.Equal(HookMode.Sync, hook.Mode);
        Assert.Contains(EventFireTypeEnum.OnProcessCompleted, hook.Events);
        Assert.Contains(EventFireTypeEnum.OnProcessTerminated, hook.Events);
        Assert.Equal(ApprovalBusinessOptions.DefaultLifecycleEvents.Length, hook.Events.Length);

        Assert.Contains(
            client.Capabilities.Gates,
            g => g.Name == SailApprovalCompletingGate.GateName);
        var gate = client.Capabilities.Gates.First(g => g.Name == SailApprovalCompletingGate.GateName);
        Assert.Equal(HookMatch.All, gate.Match);
    }

    [Fact]
    public void useApprovalBusiness_Whitelist_ProcessCodes_on_hook_and_gate()
    {
        var client = new SailClient();
        client.useApprovalBusiness(
            new[] { new StubBusiness("demo") },
            o =>
            {
                o.Match = HookMatch.Whitelist;
                o.ProcessCodes = ["purchase_apply", "leave"];
            });

        var hook = Assert.Single(
            client.Capabilities.Hooks,
            h => h.Name == SailApprovalBusinessLifecycleHook.HookName);
        Assert.Equal(HookMatch.Whitelist, hook.Match);
        Assert.Equal(new[] { "purchase_apply", "leave" }, hook.ProcessCodes);

        var gate = Assert.Single(
            client.Capabilities.Gates,
            g => g.Name == SailApprovalCompletingGate.GateName);
        Assert.Equal(HookMatch.Whitelist, gate.Match);
        Assert.Equal(new[] { "purchase_apply", "leave" }, gate.ProcessCodes);
    }

    [Fact]
    public void useApprovalBusiness_Whitelist_empty_lists_throws()
    {
        var client = new SailClient();
        var ex = Assert.Throws<InvalidOperationException>(() =>
        {
            client.useApprovalBusiness(
                new[] { new StubBusiness("demo") },
                o => { o.Match = HookMatch.Whitelist; });
        });
        Assert.Contains("Whitelist", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(client.Capabilities.Hooks);
    }

    [Fact]
    public void Completing_skips_when_GroupCodes_miss()
    {
        var handler = new ScopedBusiness();
        var gate = new SailApprovalCompletingGate(new[] { handler });
        var miss = gate.Validate(new FlowHookContext
        {
            Operation = FlowOperation.Run,
            BizChannel = handler.BizChannel,
            GroupCode = "other"
        });
        Assert.True(miss.IsOk);
        Assert.False(handler.CompletingCalled);

        var hit = gate.Validate(new FlowHookContext
        {
            Operation = FlowOperation.Run,
            BizChannel = handler.BizChannel,
            GroupCode = "dangRisk"
        });
        Assert.True(hit.IsOk);
        Assert.True(handler.CompletingCalled);
    }

    [Fact]
    public void useApprovalBusiness_registers_OnNextStepPrepare()
    {
        var client = new SailClient();
        client.useApprovalBusiness(new ISailApprovalBusiness[]
        {
            new PrepareBusiness("leave", "leaveHit"),
            new PrepareBusiness("risk", "riskHit")
        });

        Assert.NotNull(client.NextStepRoute);

        var leaveBag = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        client.NextStepRoute.Prepare(new sailflow.nextStep.NextStepRouteContext
        {
            BizChannel = "leave",
            Conditions = leaveBag
        });
        Assert.Equal("1", leaveBag["leaveHit"]);
        Assert.Equal("1", leaveBag["leaveHit2"]);
        Assert.False(leaveBag.ContainsKey("riskHit"));

        var missBag = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        client.NextStepRoute.Prepare(new sailflow.nextStep.NextStepRouteContext
        {
            BizChannel = "other",
            Conditions = missBag
        });
        Assert.Empty(missBag);
    }

    [Fact]
    public void useApprovalBusiness_skips_prepare_when_handler_does_not_override()
    {
        var client = new SailClient();
        client.useApprovalBusiness(new[] { new StubBusiness("plain") });
        Assert.NotNull(client.NextStepRoute);

        var bag = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        client.NextStepRoute.Prepare(new sailflow.nextStep.NextStepRouteContext
        {
            BizChannel = "plain",
            Conditions = bag
        });
        Assert.Empty(bag);
    }

    [Fact]
    public void useApprovalBusiness_RegisterCompletingGate_false_skips_gate()
    {
        var client = new SailClient();
        client.useApprovalBusiness(
            new[] { new StubBusiness("demo") },
            registerCompletingGate: false);

        Assert.Contains(
            client.Capabilities.Hooks,
            h => h.Name == SailApprovalBusinessLifecycleHook.HookName);
        Assert.DoesNotContain(
            client.Capabilities.Gates,
            g => g.Name == SailApprovalCompletingGate.GateName);
    }

    sealed class StubBusiness(string formCode) : SailApprovalBusinessBase
    {
        public override string BizChannel => formCode;
    }

    sealed class ScopedBusiness : SailApprovalBusinessBase
    {
        public override string BizChannel => "risk";
        public override string[]? GroupCodes => ["dangRisk"];
        public bool CompletingCalled { get; private set; }

        public override HookResult? OnCompleting(FlowOperation operation, SailApprovalBusinessContext ctx)
        {
            CompletingCalled = true;
            return HookResult.Ok();
        }
    }

    sealed class PrepareBusiness(string channel, string key) : SailApprovalBusinessBase
    {
        public override string BizChannel => channel;

        public override void OnNextStepPrepare(NextStepRouteBuilder route)
        {
            route.IfCondition(new KeyPrepare(key), o => o.Order = 40);
            route.IfCondition(new KeyPrepare(key + "2"), o => o.Order = 41);
        }
    }

    sealed class KeyPrepare(string key) : sailflow.nextStep.NextStepPrepare
    {
        protected override void Contribute(sailflow.nextStep.NextStepRouteContext ctx)
            => Set(ctx, key, "1");
    }

    sealed class ThrowingFinishBusiness : SailApprovalBusinessBase
    {
        public override string BizChannel => "ThrowBiz";
        public bool FinishCalled { get; private set; }

        public override void OnFinish(SailApprovalBusinessContext ctx)
        {
            FinishCalled = true;
            throw new InvalidOperationException("biz finish failed");
        }
    }
}
