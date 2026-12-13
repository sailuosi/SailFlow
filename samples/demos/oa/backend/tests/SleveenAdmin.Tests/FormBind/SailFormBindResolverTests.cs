using System.Text.Json;
using SleveenAdmin.Sailflow.Dto;
using SleveenAdmin.Sailflow.Service;
using Xunit;

namespace SleveenAdmin.Tests.FormBind;

/// <summary>FormBind：注册表兜底 + JSON nodes 模型。</summary>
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

    [Fact]
    public void FormBindJson_deserializes_nodes_and_params()
    {
        const string json = """
            {
              "viewType": "component",
              "view": "widgets/.../TimeOffBizPanel.vue",
              "params": { "mode": "view" },
              "nodes": {
                "apply": { "params": { "mode": "edit" } },
                "summary": {
                  "viewType": "component",
                  "view": "widgets/.../TimeOffSummaryPanel.vue",
                  "params": { "mode": "summary" }
                }
              }
            }
            """;
        var bind = JsonSerializer.Deserialize<SailFormBindDto>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
        Assert.NotNull(bind);
        Assert.Equal("component", bind!.ViewType);
        Assert.Equal("view", bind.Params!["mode"]?.ToString());
        Assert.NotNull(bind.Nodes);
        Assert.True(bind.Nodes!.ContainsKey("apply"));
        Assert.Equal("edit", bind.Nodes["apply"].Params!["mode"]?.ToString());
        Assert.Equal("widgets/.../TimeOffSummaryPanel.vue", bind.Nodes["summary"].View);
    }
}
