using System;
using System.Text.Json;
using System.Xml;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// 从 <c>sf:NodePolicy</c>/<c>sf:nodePolicy</c> 的 json 属性读取驳回落点（与 Host rejectHandlerType 对齐）。
    /// 引擎只取 Leave/Reject 落点相关字段，不解释其余产品策略。
    /// </summary>
    public static class NodePolicyRejectXml
    {
        /// <summary>
        /// 解析节点策略：写出 <paramref name="rejectMode"/>（Terminate|Previous|Starter|Specified）
        /// 与可选 <paramref name="returnActivityId"/>（仅 Specified）。
        /// 无策略或无法解析时返回 false，调用方保持缺省 Previous。
        /// </summary>
        public static bool TryRead(
            XmlNode activityXmlNode,
            out string rejectMode,
            out string returnActivityId)
        {
            rejectMode = null;
            returnActivityId = null;
            if (activityXmlNode == null)
                return false;

            var policy = activityXmlNode.SelectSingleNode(
                ".//*[local-name()='NodePolicy' or local-name()='nodePolicy']");
            if (policy == null)
                return false;

            var json = policy.Attributes?["json"]?.Value
                       ?? policy.Attributes?["sf:json"]?.Value
                       ?? policy.InnerText?.Trim();
            return TryReadJson(json, out rejectMode, out returnActivityId);
        }

        /// <summary>解析 NodePolicy json 片段中的 rejectHandlerType / returnNodeId。</summary>
        public static bool TryReadJson(
            string json,
            out string rejectMode,
            out string returnActivityId)
        {
            rejectMode = null;
            returnActivityId = null;
            if (string.IsNullOrWhiteSpace(json))
                return false;

            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                var handlerType = 0;
                if (TryGetInt(root, "rejectHandlerType", out var t)
                    || TryGetInt(root, "RejectHandlerType", out t))
                {
                    handlerType = t;
                }

                rejectMode = RejectModeCodes.FromNodePolicyHandlerType(handlerType);
                if (string.Equals(rejectMode, RejectModeCodes.Specified, StringComparison.OrdinalIgnoreCase)
                    && (TryGetString(root, "returnNodeId", out var rid)
                        || TryGetString(root, "ReturnNodeId", out rid)))
                {
                    returnActivityId = rid?.Trim() ?? "";
                }
                else
                {
                    returnActivityId = "";
                }

                return !string.IsNullOrEmpty(rejectMode);
            }
            catch
            {
                return false;
            }
        }

        static bool TryGetInt(JsonElement root, string name, out int value)
        {
            value = 0;
            if (!root.TryGetProperty(name, out var p))
                return false;
            if (p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out value))
                return true;
            if (p.ValueKind == JsonValueKind.String
                && int.TryParse(p.GetString(), out value))
                return true;
            return false;
        }

        static bool TryGetString(JsonElement root, string name, out string value)
        {
            value = null;
            if (!root.TryGetProperty(name, out var p))
                return false;
            if (p.ValueKind == JsonValueKind.String)
            {
                value = p.GetString();
                return true;
            }
            if (p.ValueKind == JsonValueKind.Number)
            {
                value = p.GetRawText();
                return true;
            }
            return false;
        }
    }
}
