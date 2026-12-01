using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// 批示区 XML 读写辅助。引擎主路径不调用；Host / 发布校验 / 设计器使用。
    /// </summary>
    public static class OpinionWallXml
    {
        public const string DefaultAttitudeVarKey = "opinionAttitude";

        public static OpinionWallDefinition ParseWall(XmlDocument xmlDoc)
        {
            if (xmlDoc == null)
                return null;
            var nsmgr = XPDLHelper.GetSailflowXmlNamespaceManager(xmlDoc);
            var process = xmlDoc.SelectSingleNode(XPDLDefinition.BPMN_StrXmlPath_Process, nsmgr)
                          ?? xmlDoc.DocumentElement?.SelectSingleNode(XPDLDefinition.BPMN_StrXmlPath_Process, nsmgr);
            if (process == null)
                return null;
            var wall = process.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_OpinionWall, nsmgr);
            return ParseWallNode(wall);
        }

        public static OpinionWallDefinition ParseWallNode(XmlNode wallNode)
        {
            if (wallNode == null)
                return null;

            var def = new OpinionWallDefinition
            {
                Enable = IsTrue(XMLHelper.GetXmlAttribute(wallNode, "enable")),
                SortMode = NullIfEmpty(XMLHelper.GetXmlAttribute(wallNode, "sortMode"))
            };

            foreach (XmlNode child in wallNode.ChildNodes)
            {
                if (child == null || child.NodeType != XmlNodeType.Element)
                    continue;
                if (!IsLocal(child, "opinionGroup"))
                    continue;
                var key = XMLHelper.GetXmlAttribute(child, "key");
                if (string.IsNullOrWhiteSpace(key))
                    continue;
                int.TryParse(XMLHelper.GetXmlAttribute(child, "sort"), out var sort);
                def.Groups.Add(new OpinionGroupDefinition
                {
                    Key = key.Trim(),
                    Title = NullIfEmpty(XMLHelper.GetXmlAttribute(child, "title")) ?? key.Trim(),
                    Sort = sort,
                    Height = NullIfEmpty(XMLHelper.GetXmlAttribute(child, "height"))
                });
            }

            def.Groups = def.Groups.OrderBy(g => g.Sort).ThenBy(g => g.Key, StringComparer.Ordinal).ToList();
            return def;
        }

        public static OpinionPolicyDefinition ParsePolicy(XmlNode activityNode)
        {
            if (activityNode == null)
                return null;
            var nsmgr = XPDLHelper.GetSailflowXmlNamespaceManager(activityNode.OwnerDocument);
            var policy = activityNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_OpinionPolicy, nsmgr);
            return ParsePolicyNode(policy);
        }

        public static OpinionPolicyDefinition ParsePolicyNode(XmlNode policyNode)
        {
            if (policyNode == null)
                return null;

            var def = new OpinionPolicyDefinition
            {
                GroupKey = NullIfEmpty(XMLHelper.GetXmlAttribute(policyNode, "groupKey")),
                AllowReply = IsTrue(XMLHelper.GetXmlAttribute(policyNode, "allowReply")),
                AllowAttachment = IsTrue(XMLHelper.GetXmlAttribute(policyNode, "allowAttachment")),
                RequireAuth = IsTrue(XMLHelper.GetXmlAttribute(policyNode, "requireAuth")),
                SameUserMode = NullIfEmpty(XMLHelper.GetXmlAttribute(policyNode, "sameUserMode")) ?? "ShowAll",
                SortMode = NullIfEmpty(XMLHelper.GetXmlAttribute(policyNode, "sortMode")),
                DefaultComment = NullIfEmpty(XMLHelper.GetXmlAttribute(policyNode, "defaultComment")),
                ShowAttitude = !IsFalse(XMLHelper.GetXmlAttribute(policyNode, "showAttitude")),
                SignFields = NullIfEmpty(XMLHelper.GetXmlAttribute(policyNode, "signFields")) ?? "name,date,time",
                WallVerbs = NullIfEmpty(XMLHelper.GetXmlAttribute(policyNode, "wallVerbs"))
            };

            foreach (XmlNode child in policyNode.ChildNodes)
            {
                if (child == null || child.NodeType != XmlNodeType.Element)
                    continue;
                if (!IsLocal(child, "attitude"))
                    continue;
                var code = XMLHelper.GetXmlAttribute(child, "code");
                if (string.IsNullOrWhiteSpace(code))
                    continue;
                def.Attitudes.Add(new OpinionAttitudeDefinition
                {
                    Code = code.Trim(),
                    Label = NullIfEmpty(XMLHelper.GetXmlAttribute(child, "label")) ?? code.Trim(),
                    BindVerb = NullIfEmpty(XMLHelper.GetXmlAttribute(child, "bindVerb")),
                    VarKey = NullIfEmpty(XMLHelper.GetXmlAttribute(child, "varKey")) ?? DefaultAttitudeVarKey,
                    DefaultComment = NullIfEmpty(XMLHelper.GetXmlAttribute(child, "defaultComment"))
                });
            }

            return def;
        }

        /// <summary>
        /// 发布校验：enable=true 零组拦截；节点 groupKey 须 ∈ 字典。
        /// </summary>
        public static IList<string> ValidateForPublish(XmlDocument xmlDoc)
        {
            var errors = new List<string>();
            if (xmlDoc == null)
                return errors;

            var wall = ParseWall(xmlDoc);
            if (wall == null)
                return errors;

            if (wall.Enable && (wall.Groups == null || wall.Groups.Count == 0))
                errors.Add("opinionWall enable=true 但未配置任何 opinionGroup，视为关闭且禁止发布。");

            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (wall.Groups != null)
            {
                foreach (var g in wall.Groups)
                {
                    if (!keys.Add(g.Key))
                        errors.Add($"opinionGroup key 重复：{g.Key}");
                }
            }

            if (!wall.IsEffectivelyEnabled)
                return errors;

            var nsmgr = XPDLHelper.GetSailflowXmlNamespaceManager(xmlDoc);
            var process = xmlDoc.SelectSingleNode(XPDLDefinition.BPMN_StrXmlPath_Process, nsmgr);
            if (process == null)
                return errors;

            foreach (XmlNode child in process.ChildNodes)
            {
                if (child == null || child.NodeType != XmlNodeType.Element)
                    continue;
                var policy = ParsePolicy(child);
                if (policy == null || string.IsNullOrWhiteSpace(policy.GroupKey))
                    continue;
                if (!keys.Contains(policy.GroupKey))
                    errors.Add($"节点 {XMLHelper.GetXmlAttribute(child, "id")} 的 opinionPolicy@groupKey={policy.GroupKey} 不在流程分组字典中。");
            }

            return errors;
        }

        static bool IsLocal(XmlNode node, string localName)
        {
            if (node == null || string.IsNullOrEmpty(localName))
                return false;
            if (string.Equals(node.LocalName, localName, StringComparison.OrdinalIgnoreCase))
                return true;
            return string.Equals(node.Name, "sf:" + localName, StringComparison.OrdinalIgnoreCase);
        }

        static bool IsTrue(string v) =>
            string.Equals(v, "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(v, "1", StringComparison.OrdinalIgnoreCase);

        static bool IsFalse(string v) =>
            string.Equals(v, "false", StringComparison.OrdinalIgnoreCase)
            || string.Equals(v, "0", StringComparison.OrdinalIgnoreCase);

        static string NullIfEmpty(string v) =>
            string.IsNullOrWhiteSpace(v) ? null : v.Trim();
    }
}
