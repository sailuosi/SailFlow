using SleveenAdmin.Sailflow.Biz.Crm;

namespace SleveenAdmin.Tests.Crm;

public class CrmReceiptStartGateTests
{
    [Fact]
    public void Draft_Without_Flow_Can_Start()
    {
        Assert.Null(CrmReceiptStartGate.DenyReason(BizDocStatus.Draft, null, null));
        Assert.Null(CrmReceiptStartGate.DenyReason(BizDocStatus.Draft, 0, null));
    }

    [Fact]
    public void Rejected_Can_Restart()
    {
        Assert.Null(CrmReceiptStartGate.DenyReason(BizDocStatus.Rejected, 1, Guid.NewGuid()));
    }

    [Theory]
    [InlineData(BizDocStatus.Running)]
    [InlineData(BizDocStatus.Approved)]
    [InlineData(BizDocStatus.Aborted)]
    public void Non_Draft_Rejected_Cannot_Start(int status)
    {
        Assert.False(string.IsNullOrWhiteSpace(CrmReceiptStartGate.DenyReason(status, 1, Guid.NewGuid())));
    }

    [Fact]
    public void Draft_With_Started_Trace_Cannot_Start()
    {
        Assert.False(string.IsNullOrWhiteSpace(CrmReceiptStartGate.DenyReason(BizDocStatus.Draft, 1, null)));
        Assert.False(string.IsNullOrWhiteSpace(CrmReceiptStartGate.DenyReason(BizDocStatus.Draft, 0, Guid.NewGuid())));
    }
}
