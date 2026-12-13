using System.Text.Json;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Sailflow.Dto;

namespace SleveenAdmin.Sailflow.Service;

/// <summary>
/// 解析办理表单绑定。
/// 优先级：发布 MetaJson.FormBindJson → 现行 meta → FormCustomViewPath(route) → BizChannel 注册表；
/// 再按 activityCode 应用 nodes 覆盖（W-F2）。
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
        var cl = string.IsNullOrWhiteSpace(client) ? "pc" : client.Trim().ToLowerInvariant();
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

        if (bind != null && !string.IsNullOrWhiteSpace(act))
            bind = ApplyNodeOverride(bind, act, ref source);

        if (bind != null)
            return ToResolved(bind, cl, source, channel, act);

        var reg = LookupRegistry(channel);
        if (reg != null)
        {
            return new ResolvedFormBindDto
            {
                Client = cl,
                ViewType = reg.ViewType,
                View = reg.View,
                BizPkProp = reg.BizPkProp,
                EditableProp = reg.EditableProp,
                Source = "registry",
                ActivityKey = string.IsNullOrWhiteSpace(act) ? null : act,
                Params = new Dictionary<string, object?>()
            };
        }

        return new ResolvedFormBindDto
        {
            Client = cl,
            ViewType = "none",
            View = "",
            Source = "none",
            ActivityKey = string.IsNullOrWhiteSpace(act) ? null : act
        };
    }

    static SailFormBindDto ApplyNodeOverride(SailFormBindDto baseBind, string activityKey, ref string source)
    {
        if (baseBind.Nodes == null || baseBind.Nodes.Count == 0)
            return baseBind;

        SailFormBindDto? node = null;
        foreach (var kv in baseBind.Nodes)
        {
            if (string.Equals(kv.Key, activityKey, StringComparison.OrdinalIgnoreCase))
            {
                node = kv.Value;
                break;
            }
        }

        if (node == null)
            return baseBind;

        source += "+node:" + activityKey;
        var merged = new SailFormBindDto
        {
            ViewType = string.IsNullOrWhiteSpace(node.ViewType) ? baseBind.ViewType : node.ViewType,
            View = string.IsNullOrWhiteSpace(node.View) ? baseBind.View : node.View,
            Params = MergeParams(baseBind.Params, node.Params),
            Nodes = baseBind.Nodes
        };
        return merged;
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

    static ResolvedFormBindDto ToResolved(
        SailFormBindDto bind,
        string client,
        string source,
        string channel,
        string activityKey)
    {
        var viewType = string.IsNullOrWhiteSpace(bind.ViewType) ? "component" : bind.ViewType!.Trim();
        var view = (bind.View ?? "").Trim();
        var reg = LookupRegistry(channel);
        if (string.IsNullOrWhiteSpace(view) && reg != null)
        {
            viewType = reg.ViewType;
            view = reg.View;
            source += "+registry";
        }

        return new ResolvedFormBindDto
        {
            Client = client,
            ViewType = viewType,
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

            if (root.TryGetProperty("view", out _) || root.TryGetProperty("View", out _))
            {
                bind = JsonSerializer.Deserialize<SailFormBindDto>(metaJson, JsonOpts);
                return bind != null && (!string.IsNullOrWhiteSpace(bind.View) || bind.Nodes is { Count: > 0 });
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
            return bind != null && (!string.IsNullOrWhiteSpace(bind.View) || bind.Nodes is { Count: > 0 });
        }
        catch
        {
            return false;
        }
    }

    sealed class RegEntry
    {
        public string ViewType { get; init; } = "component";
        public string View { get; init; } = "";
        public string BizPkProp { get; init; } = "bizPk";
        public string? EditableProp { get; init; }
    }

    const string HandlePrefix = "widgets/sailflow/common/components/handle/";

    static readonly Dictionary<string, RegEntry> Registry = new(StringComparer.OrdinalIgnoreCase)
    {
        ["TimeOff"] = new RegEntry
        {
            View = HandlePrefix + "TimeOffBizPanel.vue",
            BizPkProp = "timeOffId",
            EditableProp = "editable"
        },
        ["SailLeave"] = new RegEntry
        {
            View = HandlePrefix + "SailLeaveBizPanel.vue",
            BizPkProp = "leaveId",
            EditableProp = "editable"
        },
        ["CrmDeal"] = new RegEntry
        {
            View = HandlePrefix + "CrmDealBizPanel.vue",
            BizPkProp = "dealId"
        },
        ["CrmReceipt"] = new RegEntry
        {
            View = HandlePrefix + "CrmReceiptBizPanel.vue",
            BizPkProp = "receiptId"
        }
    };

    static RegEntry? LookupRegistry(string bizChannel)
    {
        if (string.IsNullOrWhiteSpace(bizChannel))
            return null;
        var key = bizChannel.Trim();
        if (Registry.TryGetValue(key, out var hit))
            return hit;

        if (key.StartsWith("Erp", StringComparison.OrdinalIgnoreCase))
        {
            return new RegEntry
            {
                View = HandlePrefix + "ErpBillBizPanel.vue",
                BizPkProp = "billId"
            };
        }

        return null;
    }
}
