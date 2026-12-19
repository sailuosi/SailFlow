using SleveenAdmin.Sailflow.Biz.Hosting;

namespace SleveenAdmin.Tests.Hosting;

public class BizStartGateTests
{
    [Fact]
    public void Draft_Without_Flow_Can_Start()
    {
        Assert.Null(BizStartGate.DenyReason("请假单", BizStartGate.Draft, null, null));
        Assert.Null(BizStartGate.DenyReason("请假单", BizStartGate.Draft, 0, null));
    }

    [Fact]
    public void Rejected_Can_Restart()
    {
        Assert.Null(BizStartGate.DenyReason("请假单", BizStartGate.Rejected, 1, Guid.NewGuid()));
    }

    [Theory]
    [InlineData(BizStartGate.Running)]
    [InlineData(20)]
    [InlineData(40)]
    public void Non_Draft_Rejected_Cannot_Start(int status)
    {
        Assert.False(string.IsNullOrWhiteSpace(BizStartGate.DenyReason("请假单", status, 1, Guid.NewGuid())));
    }

    [Fact]
    public void Draft_With_Started_Trace_Cannot_Start()
    {
        Assert.False(string.IsNullOrWhiteSpace(BizStartGate.DenyReason("请假单", BizStartGate.Draft, 1, null)));
        Assert.False(string.IsNullOrWhiteSpace(BizStartGate.DenyReason("请假单", BizStartGate.Draft, 0, Guid.NewGuid())));
    }

    [Fact]
    public void Bind_Same_Instance_Is_Idempotent()
    {
        var iid = Guid.NewGuid();
        Assert.Null(BizStartGate.DenyBind("请假单", BizStartGate.Running, iid, iid));
    }
}
