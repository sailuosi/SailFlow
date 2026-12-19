using System.Text.Json;
using SleveenAdmin.Sailflow.Dto;
using SleveenAdmin.Sailflow.Service;
using Xunit;

namespace SleveenAdmin.Tests.FormBind;

/// <summary>FormBind：注册表兜底 + nodes + clients（W-F4）。</summary>
public class SailFormBindResolverTests
{
    static SailFormBindResolver Sut() => new(meta: null!, release: null!);

    [Theory]
    [InlineData("TimeOff", "Biz_Sa_TimeOffHandle.vue", "timeOffId")]
    [InlineData("CrmDeal", "Biz_Sa_CrmDealHandle.vue", "dealId")]
    [InlineData("CrmReceipt", "Biz_Sa_CrmReceiptHandle.vue", "receiptId")]
    [InlineData("ErpPo", "Biz_Sa_ErpBillHandle.vue", "billId")]
    [InlineData("SailLeave", "Biz_Sail_LeaveHandle.vue", "leaveId")]
    [InlineData("PermRequest", "Biz_Sa_PermRequestHandle.vue", "permRequestId")]
    public void Resolve_registry_fallback_by_biz_channel(string channel, string viewContains, string pkProp)
    {
        var r = Sut().Resolve(processId: null, version: "1", bizChannel: channel, client: "pc");
        Assert.Equal("registry", r.Source);
        Assert.Equal("component", r.ViewType, ignoreCase: true);
        Assert.Contains(viewContains, r.View);
        Assert.Equal(pkProp, r.BizPkProp);
    }

    [Fact]
    public void Resolve_unknown_channel_is_none()
    {
        var r = Sut().Resolve(null, "1", "UnknownBiz", "pc");
        Assert.Equal("none", r.Source);
        Assert.Equal("none", r.ViewType, ignoreCase: true);
    }

    [Fact]
    public void FormBindJson_deserializes_nodes_params_and_clients()
    {
        const string json = """
            {
              "viewType": "component",
              "view": "widgets/.../Biz_Sa_TimeOffHandle.vue",
              "params": { "mode": "view" },
              "clients": {
                "app": {
                  "viewType": "route",
                  "view": "/m/timeoff/detail?id={bizPk}",
                  "params": { "layout": "compact" }
                }
              },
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
        Assert.NotNull(bind.Clients);
        Assert.Equal("route", bind.Clients!["app"].ViewType);
        Assert.NotNull(bind.Nodes);
        Assert.True(bind.Nodes!.ContainsKey("apply"));
        Assert.Equal("edit", bind.Nodes["apply"].Params!["mode"]?.ToString());
        Assert.Equal("widgets/.../TimeOffSummaryPanel.vue", bind.Nodes["summary"].View);
    }

    [Fact]
    public void ResolveBind_app_client_differs_from_pc_same_node()
    {
        var bind = new SailFormBindDto
        {
            ViewType = "component",
            View = "widgets/.../Biz_Sa_TimeOffHandle.vue",
            Params = new Dictionary<string, object?> { ["mode"] = "view" },
            Clients = new Dictionary<string, SailFormBindDto>(StringComparer.OrdinalIgnoreCase)
            {
                ["app"] = new SailFormBindDto
                {
                    ViewType = "route",
                    View = "/m/timeoff/detail?id={bizPk}&taskId={taskId}",
                    Params = new Dictionary<string, object?> { ["layout"] = "compact" }
                }
            }
        };

        var pc = Sut().ResolveBind(bind, client: "pc", activityCode: null, bizChannel: "TimeOff");
        var app = Sut().ResolveBind(bind, client: "app", activityCode: null, bizChannel: "TimeOff");

        Assert.Equal("component", pc.ViewType, ignoreCase: true);
        Assert.Contains("Biz_Sa_TimeOffHandle.vue", pc.View);
        Assert.Equal("pc", pc.Client);

        Assert.Equal("route", app.ViewType, ignoreCase: true);
        Assert.StartsWith("/m/timeoff/", app.View);
        Assert.Equal("app", app.Client);
        Assert.NotEqual(pc.View, app.View);
    }

    [Fact]
    public void ResolveBind_pad_falls_back_to_pc_then_default()
    {
        var bind = new SailFormBindDto
        {
            ViewType = "component",
            View = "widgets/.../Root.vue",
            Clients = new Dictionary<string, SailFormBindDto>(StringComparer.OrdinalIgnoreCase)
            {
                ["pc"] = new SailFormBindDto
                {
                    ViewType = "component",
                    View = "widgets/.../PcPanel.vue"
                },
                ["default"] = new SailFormBindDto
                {
                    View = "widgets/.../DefaultPanel.vue"
                }
            }
        };

        var pad = Sut().ResolveBind(bind, client: "pad", bizChannel: "TimeOff");
        Assert.Equal("pad", pad.Client);
        Assert.Contains("PcPanel.vue", pad.View);
        Assert.Contains("process.client:pc", pad.Source);

        // 仅 default、无 pc → pad 用 default（根已合并 default）
        var onlyDefault = new SailFormBindDto
        {
            View = "widgets/.../Root.vue",
            Clients = new Dictionary<string, SailFormBindDto>(StringComparer.OrdinalIgnoreCase)
            {
                ["default"] = new SailFormBindDto { View = "widgets/.../DefaultOnly.vue" }
            }
        };
        var pad2 = Sut().ResolveBind(onlyDefault, client: "pad");
        Assert.Contains("DefaultOnly.vue", pad2.View);
    }

    [Fact]
    public void ResolveBind_changing_only_app_does_not_affect_pc()
    {
        var bind = new SailFormBindDto
        {
            ViewType = "component",
            View = "widgets/.../Shared.vue",
            Clients = new Dictionary<string, SailFormBindDto>(StringComparer.OrdinalIgnoreCase)
            {
                ["app"] = new SailFormBindDto
                {
                    ViewType = "route",
                    View = "/m/only-app"
                }
            }
        };
        var before = Sut().ResolveBind(bind, "pc").View;
        bind.Clients!["app"].View = "/m/only-app-changed";
        var after = Sut().ResolveBind(bind, "pc").View;
        Assert.Equal(before, after);
        Assert.Contains("Shared.vue", after);
    }

    [Fact]
    public void Resolve_registry_timeoff_app_is_route()
    {
        var app = Sut().Resolve(null, "1", "TimeOff", "app");
        Assert.Equal("registry", app.Source);
        Assert.Equal("route", app.ViewType, ignoreCase: true);
        Assert.Contains("/m/timeoff/", app.View);

        var pc = Sut().Resolve(null, "1", "TimeOff", "pc");
        Assert.Equal("component", pc.ViewType, ignoreCase: true);
        Assert.Contains("Biz_Sa_TimeOffHandle.vue", pc.View);
    }

    [Fact]
    public void ClientFallbackChain_pad_includes_pc()
    {
        Assert.Equal(new[] { "pad", "pc" }, SailFormBindResolver.ClientFallbackChain("pad"));
        Assert.Equal(new[] { "app" }, SailFormBindResolver.ClientFallbackChain("mobile"));
        Assert.Equal("app", SailFormBindResolver.NormalizeClient("phone"));
    }
}
