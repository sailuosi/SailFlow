using System.Reflection;
using sailflow.service;
using sailflow.utils;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>P1 可单元断言的切片（不启动完整 Runtime）。</summary>
public sealed class P1AuditFixesTests
{
    [Fact]
    public void KitNotInTransaction_reason_constant()
    {
        Assert.Equal("KitNotInTransaction", WorkflowService.KitNotInTransactionReason);
    }

    [Fact]
    public void BackwardType_Reject_still_distinct_from_Sendback()
    {
        Assert.NotEqual(BackwardTypeEnum.Sendback, BackwardTypeEnum.Reject);
        Assert.Equal(4, (int)BackwardTypeEnum.Reject);
    }

    [Fact]
    public void IRuntimeFactory_has_kit_overloads_for_Withdraw_SendBack_Resend_Revise()
    {
        var t = typeof(sailflow.factory.IRuntimeFactory);
        Assert.Contains(
            t.GetMethods(),
            m => m.Name == "CreateRuntimeInstanceWithdraw"
                 && m.GetParameters().Any(p => p.ParameterType.Name.Contains("SQLBuilder")));
        Assert.Contains(
            t.GetMethods(),
            m => m.Name == "CreateRuntimeInstanceSendBack"
                 && m.GetParameters().Any(p => p.ParameterType.Name.Contains("SQLBuilder")));
        Assert.Contains(
            t.GetMethods(),
            m => m.Name == "CreateRuntimeInstanceResend"
                 && m.GetParameters().Any(p => p.ParameterType.Name.Contains("SQLBuilder")));
        Assert.Contains(
            t.GetMethods(),
            m => m.Name == "CreateRuntimeInstanceRevise"
                 && m.GetParameters().Any(p => p.ParameterType.Name.Contains("SQLBuilder")));
    }

    [Fact]
    public void AssigneeRole_Inform_is_2()
    {
        Assert.Equal(2, (int)AssigneeRoleEnum.Inform);
        Assert.Equal(1, (int)AssigneeRoleEnum.Assist);
    }
}
