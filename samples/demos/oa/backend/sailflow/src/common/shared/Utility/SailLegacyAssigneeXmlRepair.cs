using System.Xml;
using mooSQL.data;
using sailflow.data;

namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 把存量 BPMN 里的旧 Mode 名改写成现行 <c>selectModel</c>×Scope。
/// <c>ApproverPick</c> → <c>selectModel=Pick</c> + 空 type；
/// <c>StarterPick</c> → <c>selectModel=Preselect</c> + 空 type。
/// </summary>
public static class SailLegacyAssigneeXmlRepair
{
    public static bool NeedsRepair(string? xml)
    {
        if (string.IsNullOrWhiteSpace(xml))
            return false;
        return xml.IndexOf("ApproverPick", StringComparison.OrdinalIgnoreCase) >= 0
               || xml.IndexOf("StarterPick", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static bool TryRepair(string? xml, out string repaired)
    {
        repaired = xml ?? "";
        if (!NeedsRepair(xml))
            return false;

        try
        {
            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.LoadXml(xml!);
            var changed = false;
            var nodes = doc.SelectNodes(
                "//*[local-name()='assigneeResolve' or local-name()='AssigneeResolve' or local-name()='assist' or local-name()='inform']");
            if (nodes == null)
                return false;

            foreach (XmlNode node in nodes)
            {
                if (node?.Attributes == null)
                    continue;
                if (RepairNode(node))
                    changed = true;
            }

            if (!changed)
                return false;

            repaired = doc.OuterXml;
            return !string.Equals(repaired, xml, StringComparison.Ordinal);
        }
        catch (XmlException)
        {
            return false;
        }
    }

    /// <summary>启动 / 种子：改写仍含旧 Mode 名的流程定义 XML。</summary>
    public static int RepairStoredProcesses(SQLBuilder kit)
    {
        ArgumentNullException.ThrowIfNull(kit);
        var repo = kit.useRepo<ProcessEntity>();
        var rows = repo.GetList(t => t.ProcessDefId != null && t.ProcessDefId != "");
        var n = 0;
        foreach (var row in rows)
        {
            if (row == null || !TryRepair(row.XmlContent, out var repaired))
                continue;
            row.XmlContent = repaired;
            row.UpdatedDateTime = DateTime.UtcNow;
            repo.Update(row);
            n++;
        }

        return n;
    }

    static bool RepairNode(XmlNode node)
    {
        var type = ReadAttr(node, "type");
        if (!SailScopeTypeNormalizer.IsLegacyModeName(type))
            return false;

        var mode = ReadAttr(node, "selectModel");
        var nextMode = mode;
        if (string.IsNullOrWhiteSpace(nextMode))
        {
            nextMode = string.Equals(type, "StarterPick", StringComparison.OrdinalIgnoreCase)
                ? "Preselect"
                : "Pick";
        }

        WriteAttr(node, "type", "");
        WriteAttr(node, "selectModel", nextMode.Trim());
        return true;
    }

    static string ReadAttr(XmlNode node, string localName)
    {
        var attrs = node.Attributes;
        if (attrs == null)
            return "";
        foreach (XmlAttribute attr in attrs)
        {
            if (attr == null)
                continue;
            if (string.Equals(attr.LocalName, localName, StringComparison.OrdinalIgnoreCase))
                return attr.Value ?? "";
        }

        return "";
    }

    static void WriteAttr(XmlNode node, string localName, string value)
    {
        var attrs = node.Attributes;
        if (attrs == null)
            return;

        XmlAttribute? hit = null;
        var extras = new List<XmlAttribute>();
        foreach (XmlAttribute attr in attrs)
        {
            if (attr == null)
                continue;
            if (!string.Equals(attr.LocalName, localName, StringComparison.OrdinalIgnoreCase))
                continue;
            if (hit == null)
                hit = attr;
            else
                extras.Add(attr);
        }

        foreach (var extra in extras)
            attrs.Remove(extra);

        if (hit == null)
        {
            hit = node.OwnerDocument!.CreateAttribute(localName);
            attrs.Append(hit);
        }

        hit.Value = value;
    }
}
