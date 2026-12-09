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
        /// <summary>
        /// DefaultAttitudeVarKey。
        /// </summary>
        public const string DefaultAttitudeVarKey = "opinionAttitude";

        /// <summary>
        /// ParseWall。
        /// </summary>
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

        /// <summary>
        /// ParseWallNode。
        /// </summary>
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

        /// <summary>
        /// ParsePolicy。
        /// </summary>
        public static OpinionPolicyDefinition ParsePolicy(XmlNode activityNode)
        {
            if (activityNode == null)
                return null;
            var nsmgr = XPDLHelper.GetSailflowXmlNamespaceManager(activityNode.OwnerDocument);
            var policy = activityNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_OpinionPolicy, nsmgr);
            return ParsePolicyNode(policy);
        }

        /// <summary>
        /// ParsePolicyNode。
        /// </summary>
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
                WallVerbs = NullIfEmpty(XMLHelper.GetXmlAttribute(policyNode, "wallVerbs")),
                AttitudeModel = NullIfEmpty(XMLHelper.GetXmlAttribute(policyNode, "attitudeModel"))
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
                    DefaultComment = NullIfEmpty(XMLHelper.GetXmlAttribute(child, "defaultComment")),
                    SeatEffect = NullIfEmpty(XMLHelper.GetXmlAttribute(child, "seatEffect"))
                });
            }

            // Vote：运行时注入固定三态；忽略自定义 attitude*（发布校验另拒）
            if (string.Equals(def.AttitudeModel, "Vote", StringComparison.OrdinalIgnoreCase))
            {
                def.Attitudes = new List<OpinionAttitudeDefinition>
                {
                    new() { Code = "Yes", Label = "同意", VarKey = DefaultAttitudeVarKey, SeatEffect = "Agreed" },
                    new() { Code = "No", Label = "不同意", VarKey = DefaultAttitudeVarKey, SeatEffect = "Refused" },
                    new() { Code = "None", Label = "弃权", VarKey = DefaultAttitudeVarKey, SeatEffect = "Abstain" }
                };
            }

            return def;
        }

        /// <summary>
        /// 发布校验：墙分组；Vote 禁自定义态度/bindVerb；Threshold/Soft 须有反对计票入口。
        /// </summary>
        public static IList<string> ValidateForPublish(XmlDocument xmlDoc)
        {
            var errors = new List<string>();
            if (xmlDoc == null)
                return errors;

            var nsmgr = XPDLHelper.GetSailflowXmlNamespaceManager(xmlDoc);
            var process = xmlDoc.SelectSingleNode(XPDLDefinition.BPMN_StrXmlPath_Process, nsmgr)
                          ?? xmlDoc.DocumentElement?.SelectSingleNode(XPDLDefinition.BPMN_StrXmlPath_Process, nsmgr);

            var wall = ParseWall(xmlDoc);
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (wall != null)
            {
                if (wall.Enable && (wall.Groups == null || wall.Groups.Count == 0))
                    errors.Add("opinionWall enable=true 但未配置任何 opinionGroup，视为关闭且禁止发布。");

                if (wall.Groups != null)
                {
                    foreach (var g in wall.Groups)
                    {
                        if (!keys.Add(g.Key))
                            errors.Add($"opinionGroup key 重复：{g.Key}");
                    }
                }
            }

            if (process == null)
                return errors;

            foreach (XmlNode child in process.ChildNodes)
            {
                if (child == null || child.NodeType != XmlNodeType.Element)
                    continue;

                var activityId = XMLHelper.GetXmlAttribute(child, "id") ?? "?";
                ValidateVotePolicyRaw(child, activityId, errors);
                ValidateVoteSubmitKey(child, activityId, errors);
                ValidateVetoRefusePath(child, activityId, errors);
                ValidateDisagreeBindReject(child, activityId, errors);

                if (wall != null && wall.IsEffectivelyEnabled)
                {
                    var policy = ParsePolicy(child);
                    if (policy == null || string.IsNullOrWhiteSpace(policy.GroupKey))
                        continue;
                    if (!keys.Contains(policy.GroupKey))
                        errors.Add($"节点 {activityId} 的 opinionPolicy@groupKey={policy.GroupKey} 不在流程分组字典中。");
                }
            }

            return errors;
        }

        /// <summary>C16：Vote 节点禁止自定义 attitude / bindVerb（校验原始 XML，不走注入后列表）。</summary>
        static void ValidateVotePolicyRaw(XmlNode activityNode, string activityId, IList<string> errors)
        {
            var nsmgr = XPDLHelper.GetSailflowXmlNamespaceManager(activityNode.OwnerDocument);
            var policyNode = activityNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_OpinionPolicy, nsmgr);
            if (policyNode == null)
                return;
            var model = NullIfEmpty(XMLHelper.GetXmlAttribute(policyNode, "attitudeModel"));
            if (!string.Equals(model, "Vote", StringComparison.OrdinalIgnoreCase))
                return;

            foreach (XmlNode child in policyNode.ChildNodes)
            {
                if (child == null || child.NodeType != XmlNodeType.Element)
                    continue;
                if (!IsLocal(child, "attitude"))
                    continue;
                errors.Add($"节点 {activityId}：attitudeModel=Vote 禁止自定义 sf:attitude（引擎注入 Yes/No/None）。");
                var bind = NullIfEmpty(XMLHelper.GetXmlAttribute(child, "bindVerb"));
                if (bind != null)
                    errors.Add($"节点 {activityId}：attitudeModel=Vote 禁止 attitude@bindVerb。");
                break;
            }
        }

        /// <summary>Vote 须启用 Approve 或 VoteSubmit 作为计票主提交键。</summary>
        static void ValidateVoteSubmitKey(XmlNode activityNode, string activityId, IList<string> errors)
        {
            var nsmgr = XPDLHelper.GetSailflowXmlNamespaceManager(activityNode.OwnerDocument);
            var policyNode = activityNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_OpinionPolicy, nsmgr);
            if (policyNode == null)
                return;
            var model = NullIfEmpty(XMLHelper.GetXmlAttribute(policyNode, "attitudeModel"));
            if (!string.Equals(model, "Vote", StringComparison.OrdinalIgnoreCase))
                return;

            if (HasEnabledSubmitButton(activityNode, "VoteSubmit")
                || HasEnabledSubmitButton(activityNode, "Approve"))
                return;

            errors.Add(
                $"节点 {activityId}：attitudeModel=Vote 须启用 VoteSubmit 或 Approve 作为票签主提交键。");
        }

        /// <summary>C11：Threshold/Soft 下 Disagree→Reject 会跳过计票，拒发。</summary>
        static void ValidateDisagreeBindReject(XmlNode activityNode, string activityId, IList<string> errors)
        {
            var nsmgr = XPDLHelper.GetSailflowXmlNamespaceManager(activityNode.OwnerDocument);
            var leaveNode = activityNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_LeaveJudge, nsmgr);
            if (leaveNode == null)
                return;

            var leaveType = NullIfEmpty(XMLHelper.GetXmlAttribute(leaveNode, "type"));
            if (!string.Equals(leaveType, "Collaborate", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(leaveType, "GroupCollaborate", StringComparison.OrdinalIgnoreCase))
                return;

            var veto = ReadVetoPolicy(leaveNode);
            if (string.IsNullOrWhiteSpace(veto)
                || string.Equals(veto, "Any", StringComparison.OrdinalIgnoreCase))
                return;
            if (!string.Equals(veto, "Threshold", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(veto, "Soft", StringComparison.OrdinalIgnoreCase))
                return;

            var policyNode = activityNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_OpinionPolicy, nsmgr);
            if (policyNode == null)
                return;
            var model = NullIfEmpty(XMLHelper.GetXmlAttribute(policyNode, "attitudeModel"));
            if (string.Equals(model, "Vote", StringComparison.OrdinalIgnoreCase))
                return;

            foreach (XmlNode att in policyNode.ChildNodes)
            {
                if (att == null || att.NodeType != XmlNodeType.Element || !IsLocal(att, "attitude"))
                    continue;
                var code = NullIfEmpty(XMLHelper.GetXmlAttribute(att, "code")) ?? "";
                var bind = NullIfEmpty(XMLHelper.GetXmlAttribute(att, "bindVerb"));
                if (string.IsNullOrEmpty(bind)
                    || !string.Equals(bind, "Reject", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (string.Equals(code, "Disagree", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(code, "No", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(code, "Refuse", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(code, "Refused", StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add(
                        $"节点 {activityId}：vetoPolicy={veto} 禁止态度 {code} bindVerb=Reject（会跳过计票）；请用 Approve+seatEffect=Refused 或 attitudeModel=Vote。");
                    break;
                }
            }
        }

        static string ReadVetoPolicy(XmlNode leaveNode)
        {
            var parms = NullIfEmpty(XMLHelper.GetXmlAttribute(leaveNode, "params")) ?? "";
            try
            {
                var m = System.Text.RegularExpressions.Regex.Match(
                    parms,
                    "\"vetoPolicy\"\\s*:\\s*\"([^\"]+)\"",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (m.Success)
                    return m.Groups[1].Value.Trim();
            }
            catch
            {
                // ignore
            }

            return "";
        }

        /// <summary>ButtonsSetting 子元素或 json 中是否启用指定按钮（缺省未写=码表默认；VoteSubmit 缺省关）。</summary>
        static bool HasEnabledSubmitButton(XmlNode activityNode, string buttonId)
        {
            if (activityNode == null || string.IsNullOrWhiteSpace(buttonId))
                return false;

            XmlNode buttons = null;
            foreach (XmlNode n in activityNode.ChildNodes)
            {
                if (n == null || n.NodeType != XmlNodeType.Element)
                    continue;
                if (IsLocal(n, "extensionElements"))
                {
                    foreach (XmlNode c in n.ChildNodes)
                    {
                        if (c != null && c.NodeType == XmlNodeType.Element
                            && (IsLocal(c, "ButtonsSetting") || IsLocal(c, "buttonsSetting")))
                        {
                            buttons = c;
                            break;
                        }
                    }
                }
                else if (IsLocal(n, "ButtonsSetting") || IsLocal(n, "buttonsSetting"))
                {
                    buttons = n;
                }

                if (buttons != null)
                    break;
            }

            if (buttons == null)
            {
                // 未配 ButtonsSetting：Approve 默认开；VoteSubmit 默认关
                return string.Equals(buttonId, "Approve", StringComparison.OrdinalIgnoreCase);
            }

            var sawExplicit = false;
            foreach (XmlNode child in buttons.ChildNodes)
            {
                if (child == null || child.NodeType != XmlNodeType.Element || !IsLocal(child, "button"))
                    continue;
                var id = NullIfEmpty(XMLHelper.GetXmlAttribute(child, "id"));
                if (!string.Equals(id, buttonId, StringComparison.OrdinalIgnoreCase))
                    continue;
                sawExplicit = true;
                var enable = NullIfEmpty(XMLHelper.GetXmlAttribute(child, "enable"));
                if (enable == null)
                    return true;
                return !string.Equals(enable, "false", StringComparison.OrdinalIgnoreCase)
                       && enable != "0";
            }

            var json = NullIfEmpty(XMLHelper.GetXmlAttribute(buttons, "json"))
                       ?? NullIfEmpty(buttons.InnerText);
            if (!string.IsNullOrWhiteSpace(json) && json.TrimStart().StartsWith("["))
            {
                try
                {
                    var m = System.Text.RegularExpressions.Regex.Match(
                        json,
                        "\"id\"\\s*:\\s*\"" + System.Text.RegularExpressions.Regex.Escape(buttonId)
                        + "\"[\\s\\S]*?\"enable\"\\s*:\\s*(true|false)",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (m.Success)
                        return string.Equals(m.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
                    // 有 json 数组但未列出该键：Approve 仍可默开
                    if (string.Equals(buttonId, "Approve", StringComparison.OrdinalIgnoreCase))
                        return true;
                    return false;
                }
                catch
                {
                    // fall through
                }
            }

            if (sawExplicit)
                return false;
            return string.Equals(buttonId, "Approve", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Threshold/Soft 须 Vote 或显式 Refused 席路径，否则拒发。</summary>
        static void ValidateVetoRefusePath(XmlNode activityNode, string activityId, IList<string> errors)
        {
            var nsmgr = XPDLHelper.GetSailflowXmlNamespaceManager(activityNode.OwnerDocument);
            var leaveNode = activityNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_LeaveJudge, nsmgr);
            if (leaveNode == null)
                return;

            var veto = ReadVetoPolicy(leaveNode);

            if (string.IsNullOrWhiteSpace(veto)
                || string.Equals(veto, "Any", StringComparison.OrdinalIgnoreCase))
                return;
            if (!string.Equals(veto, "Threshold", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(veto, "Soft", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"节点 {activityId}：非法 vetoPolicy='{veto}'，仅允许 Any|Threshold|Soft。");
                return;
            }

            var policyNode = activityNode.SelectSingleNode(XPDLDefinition.Sf_StrXmlPath_OpinionPolicy, nsmgr);
            var attitudeModel = policyNode != null
                ? NullIfEmpty(XMLHelper.GetXmlAttribute(policyNode, "attitudeModel"))
                : null;
            if (string.Equals(attitudeModel, "Vote", StringComparison.OrdinalIgnoreCase))
                return;

            var hasRefusedSeat = false;
            if (policyNode != null)
            {
                foreach (XmlNode att in policyNode.ChildNodes)
                {
                    if (att == null || att.NodeType != XmlNodeType.Element || !IsLocal(att, "attitude"))
                        continue;
                    var seat = NullIfEmpty(XMLHelper.GetXmlAttribute(att, "seatEffect"));
                    if (string.Equals(seat, "Refused", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(seat, "Refuse", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(seat, "Disagree", StringComparison.OrdinalIgnoreCase))
                    {
                        hasRefusedSeat = true;
                        break;
                    }
                }
            }

            if (!hasRefusedSeat)
                errors.Add(
                    $"节点 {activityId}：vetoPolicy={veto} 须配置 attitudeModel=Vote 或至少一条 seatEffect=Refused 的态度（反对计票入口）。");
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
