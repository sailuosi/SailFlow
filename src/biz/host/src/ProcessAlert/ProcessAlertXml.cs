using System;
using System.Collections.Generic;
using System.Xml;
using sailflow.utils;
using sailflow.xml;

namespace sailflow.biz.ProcessAlert;

/// <summary>
/// 读取流程级 <c>sf:processAlert</c> 的办结通知字段。不进入 ConvertorBuilder。
/// </summary>
public static class ProcessAlertXml
{
    /// <summary>从整份 BPMN 文档解析办结通知配置；无节点时返回未启用空配置。</summary>
    public static ProcessCompletionNotifyConfig ParseCompletionNotify(XmlDocument? xmlDoc)
    {
        if (xmlDoc == null)
            return new ProcessCompletionNotifyConfig();

        var nsmgr = XPDLHelper.GetSailflowXmlNamespaceManager(xmlDoc);
        var process = xmlDoc.SelectSingleNode(XPDLDefinition.BPMN_StrXmlPath_Process, nsmgr)
                      ?? xmlDoc.DocumentElement?.SelectSingleNode(XPDLDefinition.BPMN_StrXmlPath_Process, nsmgr);
        if (process == null)
            return new ProcessCompletionNotifyConfig();

        var node = process.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_ProcessAlert, nsmgr);
        return ParseCompletionNotifyNode(node);
    }

    /// <summary>解析 <c>sf:processAlert</c> 节点上的办结通知属性。</summary>
    public static ProcessCompletionNotifyConfig ParseCompletionNotifyNode(XmlNode? alertNode)
    {
        var cfg = new ProcessCompletionNotifyConfig();
        if (alertNode == null)
            return cfg;

        cfg.NotifyStarterOnEnd = IsTrue(XMLHelper.GetXmlAttribute(alertNode, "notifyStarterOnEnd"));
        cfg.NotifyHandlersOnEnd = IsTrue(XMLHelper.GetXmlAttribute(alertNode, "notifyHandlersOnEnd"));
        cfg.CustomUserIds = ParseIdList(XMLHelper.GetXmlAttribute(alertNode, "notifyCustomUserIds"));
        cfg.Channels = ProcessCompletionNotifyChannel.ParseList(
            XMLHelper.GetXmlAttribute(alertNode, "notifyChannels"));
        cfg.SubjectTemplate = NullIfEmpty(XMLHelper.GetXmlAttribute(alertNode, "notifySubjectTemplate"));
        cfg.BodyTemplate = NullIfEmpty(XMLHelper.GetXmlAttribute(alertNode, "notifyBodyTemplate"));
        return cfg;
    }

    static IReadOnlyList<string> ParseIdList(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return Array.Empty<string>();

        var list = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in raw.Split(new[] { ',', ';', '|', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var id = part.Trim();
            if (id.Length == 0 || !seen.Add(id))
                continue;
            list.Add(id);
        }
        return list;
    }

    static bool IsTrue(string? v) =>
        string.Equals(v, "true", StringComparison.OrdinalIgnoreCase)
        || string.Equals(v, "1", StringComparison.OrdinalIgnoreCase);

    static string? NullIfEmpty(string? v) =>
        string.IsNullOrWhiteSpace(v) ? null : v.Trim();
}
