using System;
using sailflow.hooks;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>P2-R1-4：Sync / Create 钩子无 kit 须硬失败，禁止 UseRunSQL 回落。</summary>
public sealed class FlowHookRequireKitTests
{
    [Fact]
    public void FlowHookContext_RequireKit_throws_when_null()
    {
        var ctx = new FlowHookContext();
        var ex = Assert.Throws<InvalidOperationException>(() => ctx.RequireKit("demo.hook"));
        Assert.Contains("demo.hook", ex.Message, StringComparison.Ordinal);
        Assert.Contains("UseRunSQL", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ProcessInstanceCreateContext_RequireKit_throws_when_null()
    {
        var ctx = new ProcessInstanceCreateContext();
        var ex = Assert.Throws<InvalidOperationException>(() => ctx.RequireKit("create.hook"));
        Assert.Contains("create.hook", ex.Message, StringComparison.Ordinal);
        Assert.Contains("UseRunSQL", ex.Message, StringComparison.Ordinal);
    }
}
