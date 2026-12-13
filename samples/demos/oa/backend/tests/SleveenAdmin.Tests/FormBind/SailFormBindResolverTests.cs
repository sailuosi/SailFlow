using SleveenAdmin.Sailflow.Service;
using Xunit;

namespace SleveenAdmin.Tests.FormBind;

/// <summary>W-F1：无库时注册表兜底。</summary>
public class SailFormBindResolverTests
{
    [Theory]
    [InlineData("TimeOff", "TimeOffBizPanel.vue", "timeOffId")]
    [InlineData("CrmDeal", "CrmDealBizPanel.vue", "dealId")]
    [InlineData("CrmReceipt", "CrmReceiptBizPanel.vue", "receiptId")]
    [InlineData("ErpPo", "ErpBillBizPanel.vue", "billId")]
    [InlineData("SailLeave", "SailLeaveBizPanel.vue", "leaveId")]
    public void Resolve_registry_fallback_by_biz_channel(string channel, string viewContains, string pkProp)
    {
        var sut = new SailFormBindResolver(meta: null!, release: null!);
        // 无 processId → 直接注册表（不触达 meta/release）
        var r = sut.Resolve(processId: null, version: "1", bizChannel: channel, client: "pc");
        Assert.Equal("registry", r.Source);
        Assert.Equal("component", r.ViewType, ignoreCase: true);
        Assert.Contains(viewContains, r.View);
        Assert.Equal(pkProp, r.BizPkProp);
    }

    [Fact]
    public void Resolve_unknown_channel_is_none()
    {
        var sut = new SailFormBindResolver(meta: null!, release: null!);
        var r = sut.Resolve(null, "1", "UnknownBiz", "pc");
        Assert.Equal("none", r.Source);
    }
}
