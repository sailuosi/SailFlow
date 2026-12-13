using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Xml;
using sailflow.utils;

namespace sailflow.xml
{
    /// <summary>
    /// <c>sf:leaveJudge</c>：设计侧 closed-set 键为 XML 属性；内存/快照仍为 Params JSON。
    /// 导入期属性优先，缺失键再从旧 <c>@params</c> 补齐。
    /// </summary>
    public static class LeaveJudgeXml
    {
        static readonly string[] AttrKeys =
        {
            "completeCount",
            "completeRate",
            "vetoPolicy",
            "groupJoin",
            "groupCompleteCount",
            "groupCompleteRate",
            "gateRoles",
            "tenantRequireAll"
        };

        /// <summary>
        /// 从 leaveJudge 节点合并属性与旧 @params，返回 Params JSON（空对象时返回空串）。
        /// </summary>
        public static string MergeParamsJson(XmlNode leaveNode)
        {
            if (leaveNode == null)
                return null;

            var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            var legacy = XMLHelper.GetXmlAttribute(leaveNode, "params");
            MergeLegacyJson(dict, legacy);

            foreach (var key in AttrKeys)
            {
                var raw = NullIfEmpty(XMLHelper.GetXmlAttribute(leaveNode, key));
                if (raw == null)
                    continue;
                dict[key] = CoerceAttrValue(key, raw);
            }

            if (dict.Count == 0)
                return string.IsNullOrWhiteSpace(legacy) ? null : legacy?.Trim();

            return JsonSerializer.Serialize(dict);
        }

        /// <summary>先读 @vetoPolicy，再回落旧 @params JSON。</summary>
        public static string ReadVetoPolicy(XmlNode leaveNode)
        {
            if (leaveNode == null)
                return "";

            var attr = NullIfEmpty(XMLHelper.GetXmlAttribute(leaveNode, "vetoPolicy"));
            if (attr != null)
                return attr;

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

        /// <summary>Params JSON 是否已含 completeCount 或 completeRate。</summary>
        public static bool HasCompleteCondition(string paramsJson)
        {
            if (string.IsNullOrWhiteSpace(paramsJson))
                return false;
            return paramsJson.IndexOf("completeCount", StringComparison.OrdinalIgnoreCase) >= 0
                || paramsJson.IndexOf("completeRate", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static void MergeLegacyJson(IDictionary<string, object> dict, string legacy)
        {
            if (string.IsNullOrWhiteSpace(legacy))
                return;
            try
            {
                using var doc = JsonDocument.Parse(legacy);
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                    return;
                foreach (var prop in doc.RootElement.EnumerateObject())
                    dict[prop.Name] = ToClr(prop.Value);
            }
            catch (JsonException)
            {
                // 非法 JSON：忽略，仅用属性
            }
        }

        static object CoerceAttrValue(string key, string raw)
        {
            if (string.Equals(key, "gateRoles", StringComparison.OrdinalIgnoreCase))
            {
                // 逗号分隔 → 字符串数组（与旧 JSON 数组形态对齐）
                var parts = raw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                var list = new List<string>();
                foreach (var p in parts)
                {
                    var t = p.Trim();
                    if (t.Length > 0)
                        list.Add(t);
                }
                return list.ToArray();
            }

            if (string.Equals(key, "tenantRequireAll", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase)
                    || raw == "1")
                    return true;
                if (string.Equals(raw, "false", StringComparison.OrdinalIgnoreCase)
                    || raw == "0")
                    return false;
                return raw;
            }

            if (string.Equals(key, "completeCount", StringComparison.OrdinalIgnoreCase)
                || string.Equals(key, "completeRate", StringComparison.OrdinalIgnoreCase)
                || string.Equals(key, "groupCompleteCount", StringComparison.OrdinalIgnoreCase)
                || string.Equals(key, "groupCompleteRate", StringComparison.OrdinalIgnoreCase))
            {
                if (long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l))
                    return l;
                if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
                    return d;
            }

            return raw;
        }

        static object ToClr(JsonElement el) =>
            el.ValueKind switch
            {
                JsonValueKind.String => el.GetString(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Number => el.TryGetInt64(out var l) ? (object)l : el.GetDouble(),
                JsonValueKind.Null => null,
                JsonValueKind.Array => EnumerateArray(el),
                JsonValueKind.Object => el.GetRawText(),
                _ => el.ToString()
            };

        static object EnumerateArray(JsonElement el)
        {
            var list = new List<object>();
            foreach (var item in el.EnumerateArray())
                list.Add(ToClr(item));
            return list.ToArray();
        }

        static string NullIfEmpty(string s) =>
            string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    }
}
