using System.Globalization;
using System.Xml;

namespace sailflow.demo.miniapi.Hosting;

/// <summary>
/// miniapi 侧按钮码表 + BPMN sf:ButtonsSetting 解析（对齐宿主 SailButtonsCatalog，不依赖宿主工程）。
/// </summary>
public static class DemoButtonsCatalog
{
    public sealed class ButtonDto
    {
        public string Id { get; set; } = "";
        public string? Type { get; set; }
        public bool Enable { get; set; } = true;
        public string DisplayName { get; set; } = "";
        public string? SelectModel { get; set; }
        public string? ScopeType { get; set; }
        public string? Params { get; set; }
        public int? MinSelect { get; set; }
        public int? MaxSelect { get; set; }
        public int? Sort { get; set; }
        public int? Priority { get; set; }
        public string? Icon { get; set; }
        public string? Theme { get; set; }
        public string? Plat { get; set; }
        public string? Roles { get; set; }
        public bool? CommentRequire { get; set; }
        public bool? AttitudeRequire { get; set; }
    }

    public static IReadOnlyList<ButtonDto> Defaults { get; } =
    [
        new() { Id = "Approve", DisplayName = "通过", Enable = true, Priority = 1, Sort = 10, Theme = "success" },
        new() { Id = "VoteSubmit", DisplayName = "票签", Enable = false, Priority = 1, Sort = 10, Theme = "success", AttitudeRequire = true },
        new() { Id = "Resend", DisplayName = "重发", Enable = true, Priority = 1, Sort = 15 },
        new() { Id = "TakeOn", DisplayName = "认领", Enable = true, Priority = 1, Sort = 25 },
        new() { Id = "SendBack", DisplayName = "退回", Enable = true, Priority = 2, Sort = 10, Theme = "danger" },
        new() { Id = "Reject", DisplayName = "驳回", Enable = true, Priority = 11, Sort = 10, Theme = "danger" },
        new() { Id = "SignForward", DisplayName = "加签", Enable = true, Priority = 11, Sort = 20 },
        new() { Id = "RemoveAssignee", DisplayName = "减签", Enable = true, Priority = 11, Sort = 30 },
        new() { Id = "ChangeAssignee", DisplayName = "改派", Enable = false, Priority = 11, Sort = 40 },
        new() { Id = "AddAssignee", DisplayName = "加人", Enable = false, Priority = 11, Sort = 50 },
        new() { Id = "AddAssist", DisplayName = "协办", Enable = false, Priority = 11, Sort = 55 },
        new() { Id = "AddInform", DisplayName = "知会", Enable = false, Priority = 11, Sort = 58 },
        new() { Id = "Urge", DisplayName = "催办", Enable = false, Priority = 11, Sort = 60 },
        new() { Id = "Transfer", DisplayName = "转办", Enable = true, Priority = 11, Sort = 70 },
        new() { Id = "Delegate", DisplayName = "委派", Enable = false, Priority = 11, Sort = 80 },
        new() { Id = "Consult", DisplayName = "沟通", Enable = true, Priority = 11, Sort = 90 },
        new() { Id = "Acknowledge", DisplayName = "阅办", Enable = true, Priority = 1, Sort = 10, Theme = "primary", Roles = "1" },
        new() { Id = "RecallConsult", DisplayName = "收回沟通", Enable = true, Priority = 11, Sort = 100 },
        new() { Id = "Copyto", DisplayName = "抄送", Enable = true, Priority = 11, Sort = 110 },
        new() { Id = "Withdraw", DisplayName = "撤回", Enable = true, Priority = 11, Sort = 120 },
        new() { Id = "Jump", DisplayName = "跳转", Enable = true, Priority = 11, Sort = 140 },
        new() { Id = "Close", DisplayName = "关闭", Enable = true, Priority = 11, Sort = 150, Theme = "warning" },
        new() { Id = "Terminate", DisplayName = "终止", Enable = false, Priority = 11, Sort = 160, Theme = "danger" },
        new() { Id = "Discard", DisplayName = "作废", Enable = false, Priority = 11, Sort = 170, Theme = "danger" },
        new() { Id = "Revise", DisplayName = "修订", Enable = false, Priority = 11, Sort = 180 },
        new() { Id = "Reverse", DisplayName = "反转", Enable = false, Priority = 11, Sort = 190, Theme = "warning" },
        new() { Id = "Save", Type = "Custom", DisplayName = "保存", Enable = true, Priority = 1, Sort = 20, Theme = "primary", Roles = "0,1" },
        new() { Id = "Print", Type = "Custom", DisplayName = "打印", Enable = true, Priority = 2, Sort = 20, Roles = "0,1,2" },
        new() { Id = "Refresh", Type = "Custom", DisplayName = "刷新", Enable = true, Priority = 3, Sort = 80, Roles = "0,1,2" },
        new() { Id = "Back", Type = "Custom", DisplayName = "返回", Enable = true, Priority = 3, Sort = 90, Roles = "0,1,2" },
    ];

    public static List<ButtonDto> Merge(IEnumerable<ButtonDto>? raw)
    {
        var map = (raw ?? [])
            .Where(x => !string.IsNullOrWhiteSpace(x.Id))
            .ToDictionary(x => x.Id.Trim(), x => x, StringComparer.OrdinalIgnoreCase);

        var list = Defaults.Select(d =>
        {
            if (!map.TryGetValue(d.Id, out var hit))
                return Clone(d);
            return new ButtonDto
            {
                Id = d.Id,
                Type = NullIfEmpty(hit.Type) ?? d.Type,
                Enable = hit.Enable,
                DisplayName = string.IsNullOrWhiteSpace(hit.DisplayName) ? d.DisplayName : hit.DisplayName.Trim(),
                SelectModel = hit.SelectModel,
                ScopeType = hit.ScopeType,
                Params = hit.Params,
                MinSelect = hit.MinSelect,
                MaxSelect = hit.MaxSelect,
                Sort = hit.Sort ?? d.Sort,
                Priority = hit.Priority ?? d.Priority,
                Icon = hit.Icon,
                Theme = string.IsNullOrWhiteSpace(hit.Theme) ? d.Theme : hit.Theme,
                Plat = NullIfEmpty(hit.Plat),
                Roles = NullIfEmpty(hit.Roles) ?? d.Roles ?? "0",
                CommentRequire = hit.CommentRequire ?? d.CommentRequire,
                AttitudeRequire = hit.AttitudeRequire ?? d.AttitudeRequire
            };
        }).ToList();

        foreach (var hit in map.Values)
        {
            if (Defaults.Any(d => string.Equals(d.Id, hit.Id, StringComparison.OrdinalIgnoreCase)))
                continue;
            list.Add(new ButtonDto
            {
                Id = hit.Id.Trim(),
                Type = NullIfEmpty(hit.Type),
                Enable = hit.Enable,
                DisplayName = string.IsNullOrWhiteSpace(hit.DisplayName) ? hit.Id.Trim() : hit.DisplayName.Trim(),
                SelectModel = hit.SelectModel,
                ScopeType = hit.ScopeType,
                Params = hit.Params,
                MinSelect = hit.MinSelect,
                MaxSelect = hit.MaxSelect,
                Sort = hit.Sort,
                Priority = hit.Priority ?? 11,
                Icon = hit.Icon,
                Theme = hit.Theme,
                Plat = NullIfEmpty(hit.Plat),
                Roles = NullIfEmpty(hit.Roles) ?? "0",
                CommentRequire = hit.CommentRequire,
                AttitudeRequire = hit.AttitudeRequire
            });
        }

        return list;
    }

    public static List<ButtonDto> ParseForActivity(string? xml, string? activityId)
    {
        if (string.IsNullOrWhiteSpace(xml) || string.IsNullOrWhiteSpace(activityId))
            return Merge(null);

        try
        {
            var doc = new XmlDocument();
            doc.LoadXml(xml);
            var nsmgr = new XmlNamespaceManager(doc.NameTable);
            nsmgr.AddNamespace("bpmn", "http://www.omg.org/spec/BPMN/20100524/MODEL");

            XmlNode? activity =
                doc.SelectSingleNode($"//*[@id='{EscapeXPath(activityId)}']") ??
                doc.SelectSingleNode($"//bpmn:userTask[@id='{EscapeXPath(activityId)}']", nsmgr) ??
                doc.SelectSingleNode($"//bpmn:task[@id='{EscapeXPath(activityId)}']", nsmgr);

            if (activity == null)
                return Merge(null);

            var buttons = activity.SelectSingleNode(
                ".//*[local-name()='ButtonsSetting' or local-name()='buttonsSetting']");
            if (buttons == null)
                return Merge(null);

            var list = new List<ButtonDto>();
            foreach (XmlNode child in buttons.ChildNodes)
            {
                if (child.NodeType != XmlNodeType.Element)
                    continue;
                var local = child.LocalName ?? "";
                if (!local.Equals("button", StringComparison.OrdinalIgnoreCase))
                    continue;
                var id = Attr(child, "id");
                if (string.IsNullOrWhiteSpace(id))
                    continue;
                list.Add(new ButtonDto
                {
                    Id = id.Trim(),
                    Type = NullIfEmpty(Attr(child, "type")),
                    Enable = !string.Equals(Attr(child, "enable"), "false", StringComparison.OrdinalIgnoreCase),
                    DisplayName = Attr(child, "displayName") ?? id.Trim(),
                    SelectModel = NullIfEmpty(Attr(child, "selectModel")),
                    ScopeType = NullIfEmpty(Attr(child, "scopeType")),
                    Params = NullIfEmpty(Attr(child, "params")),
                    MinSelect = ParseInt(Attr(child, "minSelect")),
                    MaxSelect = ParseInt(Attr(child, "maxSelect")),
                    Sort = ParseInt(Attr(child, "sort")),
                    Priority = ParseInt(Attr(child, "priority")),
                    Icon = NullIfEmpty(Attr(child, "icon")),
                    Theme = NullIfEmpty(Attr(child, "theme")),
                    Plat = NullIfEmpty(Attr(child, "plat")),
                    Roles = NullIfEmpty(Attr(child, "roles")),
                    CommentRequire = ParseBool(Attr(child, "commentRequire")),
                    AttitudeRequire = ParseBool(Attr(child, "attitudeRequire"))
                });
            }

            return Merge(list);
        }
        catch
        {
            return Merge(null);
        }
    }

    static ButtonDto Clone(ButtonDto d) => new()
    {
        Id = d.Id,
        Type = d.Type,
        Enable = d.Enable,
        DisplayName = d.DisplayName,
        SelectModel = d.SelectModel,
        ScopeType = d.ScopeType,
        Params = d.Params,
        MinSelect = d.MinSelect,
        MaxSelect = d.MaxSelect,
        Sort = d.Sort,
        Priority = d.Priority,
        Icon = d.Icon,
        Theme = d.Theme,
        Plat = d.Plat,
        Roles = d.Roles,
        CommentRequire = d.CommentRequire,
        AttitudeRequire = d.AttitudeRequire
    };

    static string? Attr(XmlNode node, string name) =>
        (node as XmlElement)?.GetAttribute(name);

    static string EscapeXPath(string value) => value.Replace("'", "&apos;");

    static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    static int? ParseInt(string? s) =>
        int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : null;

    static bool? ParseBool(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        if (bool.TryParse(s, out var b)) return b;
        if (s == "1") return true;
        if (s == "0") return false;
        return null;
    }
}
