using System.Text.Json;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Dto;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>
/// 解析办理表单绑定。
/// 优先级：发布 MetaJson.FormBindJson → 现行 meta → FormCustomViewPath(route) → BizChannel 注册表；
/// 节点覆盖（W-F2）+ 端切片 clients（W-F4，Pad 回落 pad→pc→default）。
/// </summary>
[Scoped]
public class SailFormBindResolver
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly SailProcessMetaService _meta;
    private readonly SailReleaseService _release;

    public SailFormBindResolver(SailProcessMetaService meta, SailReleaseService release)
    {
        _meta = meta;
        _release = release;
    }

    public ResolvedFormBindDto Resolve(
        string? processId,
        string? version,
        string? bizChannel,
        string client = "pc",
        string? activityCode = null)
    {
        var cl = NormalizeClient(client);
        var channel = (bizChannel ?? "").Trim();
        var act = (activityCode ?? "").Trim();

        SailFormBindDto? bind = null;
        var source = "none";

        if (!string.IsNullOrWhiteSpace(processId)
            && _release.TryUseRelease(processId, version ?? "1", out var release)
            && release != null
            && TryParseBind(release.MetaJson, out var fromRelease, preferMetaEntity: true))
        {
            bind = fromRelease;
            source = "release";
        }
        else if (!string.IsNullOrWhiteSpace(processId))
        {
            var live = _meta.GetMeta(processId, string.IsNullOrWhiteSpace(version) ? "1" : version!);
            if (live != null && TryParseBindJson(live.FormBindJson, out var fromLive))
            {
                bind = fromLive;
                source = "meta";
            }
            else if (live != null && !string.IsNullOrWhiteSpace(live.FormCustomViewPath))
            {
                bind = new SailFormBindDto
                {
                    ViewType = "route",
                    View = live.FormCustomViewPath.Trim()
                };
                source = "viewPath";
            }
        }

        return ResolveBind(bind, cl, act, channel, source);
    }

    /// <summary>纯绑定对象解析（单测 / 内存配置）。</summary>
    public ResolvedFormBindDto ResolveBind(
        SailFormBindDto? bind,
        string client = "pc",
        string? activityCode = null,
        string? bizChannel = null,
        string source = "meta")
    {
        var cl = NormalizeClient(client);
        var channel = (bizChannel ?? "").Trim();
        var act = (activityCode ?? "").Trim();
        var src = source;

        SailFormBindDto? layer = null;
        if (bind != null)
        {
            layer = ApplyProcessAndNode(bind, cl, act, ref src);
        }

        if (layer != null && HasDisplay(layer))
            return ToResolved(layer, cl, src, channel, act);

        var reg = LookupRegistry(channel, cl);
        if (reg != null)
        {
            return new ResolvedFormBindDto
            {
                Client = cl,
                ViewType = reg.ViewType,
                View = reg.View,
                BizPkProp = reg.BizPkProp,
                EditableProp = reg.EditableProp,
                Source = layer == null ? "registry" : src + "+registry",
                ActivityKey = string.IsNullOrWhiteSpace(act) ? null : act,
                Params = layer?.Params ?? new Dictionary<string, object?>()
            };
        }

        if (layer != null)
            return ToResolved(layer, cl, src, channel, act);

        return new ResolvedFormBindDto
        {
            Client = cl,
            ViewType = "none",
            View = "",
            Source = "none",
            ActivityKey = string.IsNullOrWhiteSpace(act) ? null : act
        };
    }

    static SailFormBindDto ApplyProcessAndNode(
        SailFormBindDto bind,
        string client,
        string activityKey,
        ref string source)
    {
        // 流程级：根字段 ∪ clients.default ∪ clients[链]
        var merged = CloneFields(bind);
        merged = OverlayClientChain(merged, bind.Clients, client, ref source, prefix: "process");

        if (string.IsNullOrWhiteSpace(activityKey) || bind.Nodes == null || bind.Nodes.Count == 0)
            return merged;

        SailFormBindDto? node = null;
        foreach (var kv in bind.Nodes)
        {
            if (string.Equals(kv.Key, activityKey, StringComparison.OrdinalIgnoreCase))
            {
                node = kv.Value;
                break;
            }
        }

        if (node == null)
            return merged;

        source += "+node:" + activityKey;
        // 节点通用字段覆盖
        merged = OverlayFields(merged, node);
        // 节点端切片
        merged = OverlayClientChain(merged, node.Clients, client, ref source, prefix: "node");
        return merged;
    }

    /// <summary>clients.default 再 clients[端链首个命中]。Pad：pad→pc。</summary>
    static SailFormBindDto OverlayClientChain(
        SailFormBindDto current,
        Dictionary<string, SailFormBindDto>? clients,
        string client,
        ref string source,
        string prefix)
    {
        if (clients == null || clients.Count == 0)
            return current;

        var result = current;
        if (TryGetClient(clients, "default", out var defSlice) && defSlice != null)
        {
            result = OverlayFields(result, defSlice);
            source += $"+{prefix}.client:default";
        }

        foreach (var key in ClientFallbackChain(client))
        {
            if (string.Equals(key, "default", StringComparison.OrdinalIgnoreCase))
                continue;
            if (!TryGetClient(clients, key, out var slice) || slice == null)
                continue;
            result = OverlayFields(result, slice);
            source += $"+{prefix}.client:{key}";
            break;
        }

        return result;
    }

    /// <summary>端回落链（不含 default；default 已单独合并）。</summary>
    public static IReadOnlyList<string> ClientFallbackChain(string client)
    {
        var cl = NormalizeClient(client);
        return cl switch
        {
            "pad" => new[] { "pad", "pc" },
            "app" => new[] { "app" },
            "pc" => new[] { "pc" },
            _ => new[] { cl }
        };
    }

    public static string NormalizeClient(string? client)
    {
        var c = string.IsNullOrWhiteSpace(client) ? "pc" : client.Trim().ToLowerInvariant();
        return c switch
        {
            "mobile" => "app",
            "phone" => "app",
            "tablet" => "pad",
            _ => c
        };
    }

    static bool TryGetClient(
        Dictionary<string, SailFormBindDto> clients,
        string key,
        out SailFormBindDto? slice)
    {
        foreach (var kv in clients)
        {
            if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                slice = kv.Value;
                return true;
            }
        }

        slice = null;
        return false;
    }

    static SailFormBindDto CloneFields(SailFormBindDto src) =>
        new()
        {
            ViewType = src.ViewType,
            View = src.View,
            Params = CloneParams(src.Params)
        };

    static SailFormBindDto OverlayFields(SailFormBindDto bas, SailFormBindDto over)
    {
        return new SailFormBindDto
        {
            ViewType = string.IsNullOrWhiteSpace(over.ViewType) ? bas.ViewType : over.ViewType,
            View = string.IsNullOrWhiteSpace(over.View) ? bas.View : over.View,
            Params = MergeParams(bas.Params, over.Params)
        };
    }

    static Dictionary<string, object?>? CloneParams(Dictionary<string, object?>? src)
    {
        if (src == null) return null;
        return new Dictionary<string, object?>(src, StringComparer.OrdinalIgnoreCase);
    }

    static Dictionary<string, object?>? MergeParams(
        Dictionary<string, object?>? bas,
        Dictionary<string, object?>? over)
    {
        if (bas == null && over == null) return null;
        var d = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        if (bas != null)
        {
            foreach (var kv in bas)
                d[kv.Key] = kv.Value;
        }

        if (over != null)
        {
            foreach (var kv in over)
                d[kv.Key] = kv.Value;
        }

        return d;
    }

    static bool HasDisplay(SailFormBindDto layer) =>
        !string.IsNullOrWhiteSpace(layer.View);

    static ResolvedFormBindDto ToResolved(
        SailFormBindDto bind,
        string client,
        string source,
        string channel,
        string activityKey)
    {
        var viewType = string.IsNullOrWhiteSpace(bind.ViewType) ? "component" : bind.ViewType!.Trim();
        var view = (bind.View ?? "").Trim();
        var reg = LookupRegistry(channel, client);
        if (string.IsNullOrWhiteSpace(view) && reg != null)
        {
            viewType = reg.ViewType;
            view = reg.View;
            source += "+registry";
        }

        return new ResolvedFormBindDto
        {
            Client = client,
            ViewType = string.IsNullOrWhiteSpace(view) ? "none" : viewType,
            View = view,
            Params = bind.Params ?? new Dictionary<string, object?>(),
            BizPkProp = reg?.BizPkProp,
            EditableProp = reg?.EditableProp,
            Source = source,
            ActivityKey = string.IsNullOrWhiteSpace(activityKey) ? null : activityKey
        };
    }

    static bool TryParseBind(string? metaJson, out SailFormBindDto? bind, bool preferMetaEntity)
    {
        bind = null;
        if (string.IsNullOrWhiteSpace(metaJson) || metaJson.Trim() == "{}")
            return false;
        try
        {
            using var doc = JsonDocument.Parse(metaJson);
            var root = doc.RootElement;
            if (preferMetaEntity
                && root.TryGetProperty("FormBindJson", out var fb)
                && fb.ValueKind == JsonValueKind.String)
            {
                return TryParseBindJson(fb.GetString(), out bind);
            }

            if (root.TryGetProperty("formBindJson", out var fb2)
                && fb2.ValueKind == JsonValueKind.String)
            {
                return TryParseBindJson(fb2.GetString(), out bind);
            }

            if (root.TryGetProperty("view", out _)
                || root.TryGetProperty("View", out _)
                || root.TryGetProperty("clients", out _)
                || root.TryGetProperty("Clients", out _))
            {
                bind = JsonSerializer.Deserialize<SailFormBindDto>(metaJson, JsonOpts);
                return IsMeaningfulBind(bind);
            }
        }
        catch
        {
            return false;
        }

        return false;
    }

    static bool TryParseBindJson(string? json, out SailFormBindDto? bind)
    {
        bind = null;
        if (string.IsNullOrWhiteSpace(json) || json.Trim() == "{}")
            return false;
        try
        {
            bind = JsonSerializer.Deserialize<SailFormBindDto>(json, JsonOpts);
            return IsMeaningfulBind(bind);
        }
        catch
        {
            return false;
        }
    }

    static bool IsMeaningfulBind(SailFormBindDto? bind) =>
        bind != null
        && (!string.IsNullOrWhiteSpace(bind.View)
            || bind.Nodes is { Count: > 0 }
            || bind.Clients is { Count: > 0 });

    sealed class RegEntry
    {
        public string ViewType { get; init; } = "component";
        public string View { get; init; } = "";
        public string BizPkProp { get; init; } = "bizPk";
        public string? EditableProp { get; init; }
        public Dictionary<string, RegEntry>? Clients { get; init; }
    }

    static readonly Dictionary<string, RegEntry> Registry = new(StringComparer.OrdinalIgnoreCase)
    {
        ["TimeOff"] = new RegEntry
        {
            View = "widgets/sailflow/common/views/mine/oa/Page/Biz_Sa_TimeOffHandle.vue",
            BizPkProp = "timeOffId",
            EditableProp = "editable",
            Clients = new Dictionary<string, RegEntry>(StringComparer.OrdinalIgnoreCase)
            {
                ["app"] = new RegEntry
                {
                    ViewType = "route",
                    View = "/m/timeoff/detail?id={bizPk}&pi={pi}&taskId={taskId}",
                    BizPkProp = "timeOffId",
                    EditableProp = "editable"
                }
            }
        },
        ["SailLeave"] = new RegEntry
        {
            View = "widgets/sailflow/common/views/mine/demo/Page/Biz_Sail_LeaveHandle.vue",
            BizPkProp = "leaveId",
            EditableProp = "editable"
        },
        ["CrmDeal"] = new RegEntry
        {
            View = "widgets/officeman/views/crm/deal/Page/Biz_Sa_CrmDealHandle.vue",
            BizPkProp = "dealId"
        },
        ["CrmReceipt"] = new RegEntry
        {
            View = "widgets/officeman/views/crm/receipt/Page/Biz_Sa_CrmReceiptHandle.vue",
            BizPkProp = "receiptId"
        },
        ["PermRequest"] = new RegEntry
        {
            View = "widgets/sysext/views/Access/permRequests/Page/Biz_Sa_PermRequestHandle.vue",
            BizPkProp = "permRequestId"
        }
    };

    static RegEntry? LookupRegistry(string bizChannel, string client)
    {
        if (string.IsNullOrWhiteSpace(bizChannel))
            return null;
        var key = bizChannel.Trim();
        RegEntry? hit = null;
        if (Registry.TryGetValue(key, out var found))
            hit = found;
        else if (key.StartsWith("Erp", StringComparison.OrdinalIgnoreCase))
        {
            hit = new RegEntry
            {
                View = "widgets/officeman/views/erp/bill/Page/Biz_Sa_ErpBillHandle.vue",
                BizPkProp = "billId"
            };
        }

        if (hit == null)
            return null;

        // 注册表端切片：client 链 → default → 根
        if (hit.Clients != null)
        {
            foreach (var ck in ClientFallbackChain(client))
            {
                if (TryGetRegClient(hit.Clients, ck, out var slice) && slice != null)
                    return MergeReg(hit, slice);
            }

            if (TryGetRegClient(hit.Clients, "default", out var def) && def != null)
                return MergeReg(hit, def);
        }

        return hit;
    }

    static bool TryGetRegClient(
        Dictionary<string, RegEntry> clients,
        string key,
        out RegEntry? slice)
    {
        foreach (var kv in clients)
        {
            if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                slice = kv.Value;
                return true;
            }
        }

        slice = null;
        return false;
    }

    static RegEntry MergeReg(RegEntry bas, RegEntry over) =>
        new()
        {
            ViewType = string.IsNullOrWhiteSpace(over.ViewType) ? bas.ViewType : over.ViewType,
            View = string.IsNullOrWhiteSpace(over.View) ? bas.View : over.View,
            BizPkProp = string.IsNullOrWhiteSpace(over.BizPkProp) ? bas.BizPkProp : over.BizPkProp,
            EditableProp = over.EditableProp ?? bas.EditableProp
        };
}
