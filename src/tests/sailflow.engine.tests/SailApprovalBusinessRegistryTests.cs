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
    public void Duplicate_FormCode_throws()
    {
        var a = new StubBusiness("Leave");
        var b = new StubBusiness("leave");
        var ex = Assert.Throws<InvalidOperationException>(() =>
            new SailApprovalBusinessRegistry(new ISailApprovalBusiness[] { a, b }));
        Assert.Contains("Duplicate", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void OnFinish_throw_is_not_swallowed_by_hook()
    {
        var handler = new ThrowingFinishBusiness();
        var hook = new SailApprovalBusinessLifecycleHook(new[] { handler });
        Assert.Throws<InvalidOperationException>(() =>
            hook.Handle(new FlowHookContext
            {
                BizChannel = handler.FormCode,
                BizPK = "pk1",
                EventType = EventFireTypeEnum.OnProcessCompleted
            }));
        Assert.True(handler.FinishCalled);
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
        public override string FormCode => formCode;
    }

    sealed class ThrowingFinishBusiness : SailApprovalBusinessBase
    {
        public override string FormCode => "ThrowBiz";
        public bool FinishCalled { get; private set; }

        public override void OnFinish(SailApprovalBusinessContext ctx)
        {
            FinishCalled = true;
            throw new InvalidOperationException("biz finish failed");
        }
    }
}
