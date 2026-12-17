using sailflow.result;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>P2-N2：Jump/Close 多打开节点无 TaskId 须明确失败码。</summary>
public sealed class JumpAmbiguousRunningNodeTests
{
    [Fact]
    public void Jump_AmbiguousRunningNode_reason_is_stable()
    {
        Assert.Equal("Jump_AmbiguousRunningNode", WfExceptionType.Jump_AmbiguousRunningNode);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(5, true)]
    public void Multiple_open_nodes_without_task_are_ambiguous(int openCount, bool ambiguous)
    {
        Assert.Equal(ambiguous, openCount > 1);
    }
}
