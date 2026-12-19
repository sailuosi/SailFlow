using sailflow.scenario.core.Model;

namespace sailflow.scenario.wpf.Services;

/// <summary>按办理 OA 动词将场景归入中文分组（工作台左侧）。</summary>
public static class VerbGroupCatalog
{
    public static readonly IReadOnlyList<string> Order =
    [
        "发起同意",
        "加签",
        "退回驳回",
        "转办改派",
        "沟通阅办",
        "认领委派",
        "会签Leave",
        "生命周期",
        "消息信号",
        "网关条件",
        "自动节点",
        "业务钩子",
        "其它"
    ];

    public static string Resolve(ScenarioPackage package)
    {
        if (string.Equals(package.Suite, "bizhooks", StringComparison.OrdinalIgnoreCase))
            return "业务钩子";

        var tags = package.Tags
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim().ToLowerInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var verbs = package.Steps
            .Select(s => s.Verb.Trim().ToLowerInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var id = package.Id.ToLowerInvariant();

        bool HasTag(params string[] keys) => keys.Any(tags.Contains);
        bool HasVerb(params string[] keys) => keys.Any(verbs.Contains);
        bool IdHas(params string[] keys) => keys.Any(k => id.Contains(k, StringComparison.OrdinalIgnoreCase));

        if (HasTag("signforward") || HasVerb("signforward") || IdHas("signforward"))
            return "加签";
        if (HasTag("reject", "sendback", "resend") || HasVerb("reject", "sendback", "resend")
            || IdHas("reject", "sendback"))
            return "退回驳回";
        if (HasTag("transfer", "changeassignee", "removeassignee", "addassignee", "addassist", "addinform")
            || HasVerb("transfer", "changeassignee", "removeassignee", "addassignee", "addassist", "addinform")
            || IdHas("transfer", "change-assignee", "remove-assignee", "add-assignee", "add-assist", "add-inform"))
            return "转办改派";
        if (HasTag("consult", "acknowledge", "recallconsult")
            || HasVerb("consult", "acknowledge", "recallconsult")
            || IdHas("consult", "recall"))
            return "沟通阅办";
        if (HasTag("takeon", "claim", "delegate") || HasVerb("takeon", "claim", "delegate")
            || IdHas("takeon", "delegate"))
            return "认领委派";
        if (HasTag("signtogether", "grouprace", "groupcollaborate", "captain", "race", "sequence")
            || IdHas("signtogether", "group-race", "group-collaborate", "captain", "race-signforward", "sequence"))
            return "会签Leave";
        if (HasTag("urge", "suspend", "resume", "cancel", "withdraw", "jump", "close", "discard", "terminate", "revise", "reverse")
            || HasVerb("urge", "suspend", "resume", "cancel", "withdraw", "jump", "close", "discard", "terminate", "revise", "reverse")
            || IdHas("urge", "suspend", "cancel", "withdraw", "jump", "close", "discard", "terminate", "revise", "reverse"))
            return "生命周期";
        if (HasTag("message", "signal", "mq", "runauto", "startbymessage", "consumemessage", "consumesignal", "throw", "timer", "conditional")
            || HasVerb("startbymessage", "runauto", "consumemessage", "consumesignal", "startbytimer", "savevariable")
            || IdHas("message", "signal", "run-auto", "consume", "timer", "conditional", "start-by"))
            return "消息信号";
        if (HasTag("xor", "and", "or", "gateway", "approvalor") || IdHas("branch", "gateway", "xor", "parallel-and", "or-gateway", "approval-or"))
            return "网关条件";
        if (HasTag("script", "service") || IdHas("script", "service"))
            return "自动节点";
        if (HasVerb("start", "approve", "run") || IdHas("linear", "approve", "nested-subprocess", "complex-route", "prepare"))
            return "发起同意";

        return "其它";
    }

    public static int SortIndex(string group)
    {
        var i = Order.ToList().FindIndex(g => string.Equals(g, group, StringComparison.Ordinal));
        return i < 0 ? Order.Count : i;
    }
}
