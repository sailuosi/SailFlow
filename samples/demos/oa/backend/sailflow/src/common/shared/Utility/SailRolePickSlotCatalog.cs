using System.Xml;
using sailflow.assignee;
using sailflow.utils;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 从 BPMN 读取用户任务主办 / 协办 / 知会席的 selectModel、Scope 与人数约束。
/// 仅 selectModel=Pick 的席需要发送当次选人。
/// </summary>
public static class SailRolePickSlotCatalog
{
    public sealed class Slot
    {
        /// <summary>0 主办 / 1 协办 / 2 知会。</summary>
        public int AssigneeRole { get; set; }
        public string SelectModel { get; set; } = "";
        public string? ScopeType { get; set; }
        public string? ScopeParams { get; set; }
        public int MinSelect { get; set; } = AssigneeSelectConstraints.DefaultMinSelect;
        public int? MaxSelect { get; set; }
        public bool Required => MinSelect >= 1;
        public bool AllowMulti => MaxSelect == null || MaxSelect > 1;
    }

    public static IList<Slot> ReadPickSlots(string? xml, string? activityId)
    {
        var list = new List<Slot>();
        if (string.IsNullOrWhiteSpace(xml) || string.IsNullOrWhiteSpace(activityId))
            return list;

        var doc = new XmlDocument();
        doc.LoadXml(xml);
        var nsmgr = new XmlNamespaceManager(doc.NameTable);
        nsmgr.AddNamespace("bpmn", "http://www.omg.org/spec/BPMN/20100524/MODEL");
        nsmgr.AddNamespace("sf", "http://www.sailflow.com/schema/sf");

        var id = activityId.Trim();
        var task = doc.SelectSingleNode(
                       $"//*[(local-name()='userTask' or local-name()='task') and @id='{EscapeXml(id)}']")
                   ?? FindTaskById(doc, id);
        if (task == null)
            return list;

        var resolve = task.SelectSingleNode(
            ".//*[local-name()='assigneeResolve' or local-name()='AssigneeResolve']");
        if (resolve == null)
            return list;

        TryAddPickSlot(list, resolve, (int)AssigneeRoleEnum.Host);

        foreach (XmlNode child in resolve.ChildNodes)
        {
            if (child == null || child.NodeType != XmlNodeType.Element)
                continue;
            var local = child.LocalName ?? "";
            if (string.Equals(local, "assist", StringComparison.OrdinalIgnoreCase))
                TryAddPickSlot(list, child, (int)AssigneeRoleEnum.Assist);
            else if (string.Equals(local, "inform", StringComparison.OrdinalIgnoreCase))
                TryAddPickSlot(list, child, (int)AssigneeRoleEnum.Inform);
        }

        return list;
    }

    static XmlNode? FindTaskById(XmlDocument doc, string activityId)
    {
        var tasks = doc.SelectNodes("//*[local-name()='userTask' or local-name()='task']");
        if (tasks == null)
            return null;
        foreach (XmlNode task in tasks)
        {
            var id = task.Attributes?["id"]?.Value?.Trim();
            if (string.Equals(id, activityId, StringComparison.OrdinalIgnoreCase))
                return task;
        }

        return null;
    }

    static void TryAddPickSlot(List<Slot> list, XmlNode node, int assigneeRole)
    {
        var selectModel = node.Attributes?["selectModel"]?.Value
                          ?? node.Attributes?["sf:selectModel"]?.Value
                          ?? "";
        var type = node.Attributes?["type"]?.Value
                   ?? node.Attributes?["sf:type"]?.Value
                   ?? node.Attributes?["Type"]?.Value;
        if (string.IsNullOrWhiteSpace(selectModel)
            && string.Equals((type ?? "").Trim(), "ApproverPick", StringComparison.OrdinalIgnoreCase))
        {
            selectModel = AssigneeSelectModelCodes.Pick;
        }

        if (!string.Equals(selectModel.Trim(), AssigneeSelectModelCodes.Pick, StringComparison.OrdinalIgnoreCase))
            return;

        var parms = node.Attributes?["params"]?.Value
                    ?? node.Attributes?["sf:params"]?.Value;
        var scopeType = SailScopeTypeNormalizer.ForPreview(type);
        var pair = ConfigPair.Create(
            scopeType ?? "",
            AssigneeSelectModelCodes.Pick,
            ConfigPairJson.ParseParams(parms));
        list.Add(new Slot
        {
            AssigneeRole = assigneeRole,
            SelectModel = AssigneeSelectModelCodes.Pick,
            ScopeType = scopeType,
            ScopeParams = string.IsNullOrWhiteSpace(parms) ? null : parms.Trim(),
            MinSelect = AssigneeSelectConstraints.GetMinSelect(pair),
            MaxSelect = AssigneeSelectConstraints.GetMaxSelect(pair)
        });
    }

    static string EscapeXml(string value) =>
        value.Replace("'", "&apos;", StringComparison.Ordinal);
}
