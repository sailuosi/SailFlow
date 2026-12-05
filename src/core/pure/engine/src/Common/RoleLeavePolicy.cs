using System;
using System.Text.Json;

namespace sailflow.utils
{
    /// <summary>
    /// 节点离开时非主办席处置动作（办理角色 R12 / <c>sf:roleLeave</c>）。
    /// </summary>
    public enum RoleLeaveAction
    {
        /// <summary>取消：Canceled + ActivityCancelled。</summary>
        Cancel = 0,

        /// <summary>系统代阅：Completed + ActivityAutoCompleted。</summary>
        Complete = 1,

        /// <summary>保持打开，可继续 Acknowledge。</summary>
        Keep = 2
    }

    /// <summary>
    /// <c>sf:roleLeave@params</c>：协办 / 知会离开策略。
    /// 缺省 assist=Cancel、inform=Keep；沟通参与者跟随 assist。
    /// </summary>
    public sealed class RoleLeavePolicy
    {
        public const string ActionCancel = "Cancel";
        public const string ActionComplete = "Complete";
        public const string ActionKeep = "Keep";

        public RoleLeaveAction Assist { get; init; } = RoleLeaveAction.Cancel;

        public RoleLeaveAction Inform { get; init; } = RoleLeaveAction.Keep;

        public static RoleLeavePolicy Default { get; } = new();

        /// <summary>
        /// 解析 JSON；空/非法结构 → 默认；单键非法值 → 该键回落默认（不抛）。
        /// 发布期严格校验见 <see cref="TryValidate"/>。
        /// </summary>
        public static RoleLeavePolicy Parse(string paramsJson)
        {
            if (string.IsNullOrWhiteSpace(paramsJson))
                return Default;

            try
            {
                using var doc = JsonDocument.Parse(paramsJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                    return Default;

                var assist = TryReadAction(doc.RootElement, "assist", out var a)
                    ? a
                    : RoleLeaveAction.Cancel;
                var inform = TryReadAction(doc.RootElement, "inform", out var i)
                    ? i
                    : RoleLeaveAction.Keep;

                return new RoleLeavePolicy { Assist = assist, Inform = inform };
            }
            catch (JsonException)
            {
                return Default;
            }
        }

        /// <summary>
        /// 发布校验：有 params 时，出现的 assist/inform 必须为三态之一。
        /// 返回 null 表示通过；否则为人读错误文案。
        /// </summary>
        public static string TryValidate(string paramsJson)
        {
            if (string.IsNullOrWhiteSpace(paramsJson))
                return null;

            try
            {
                using var doc = JsonDocument.Parse(paramsJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                    return "roleLeave params must be a JSON object";

                if (HasProperty(doc.RootElement, "assist", out var assistEl)
                    && !TryParseActionToken(ReadToken(assistEl), out _))
                {
                    return "roleLeave.assist must be Cancel|Complete|Keep";
                }

                if (HasProperty(doc.RootElement, "inform", out var informEl)
                    && !TryParseActionToken(ReadToken(informEl), out _))
                {
                    return "roleLeave.inform must be Cancel|Complete|Keep";
                }

                return null;
            }
            catch (JsonException)
            {
                return "roleLeave params is not valid JSON";
            }
        }

        public RoleLeaveAction ForAssist() => Assist;

        public RoleLeaveAction ForInform() => Inform;

        static bool TryReadAction(JsonElement root, string name, out RoleLeaveAction action)
        {
            action = default;
            if (!HasProperty(root, name, out var el))
                return false;
            return TryParseActionToken(ReadToken(el), out action);
        }

        static bool HasProperty(JsonElement root, string name, out JsonElement el)
        {
            if (root.TryGetProperty(name, out el))
                return true;
            foreach (var p in root.EnumerateObject())
            {
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    el = p.Value;
                    return true;
                }
            }
            el = default;
            return false;
        }

        static string ReadToken(JsonElement el) =>
            el.ValueKind switch
            {
                JsonValueKind.String => el.GetString(),
                JsonValueKind.Null => null,
                _ => el.ToString()
            };

        public static bool TryParseActionToken(string raw, out RoleLeaveAction action)
        {
            action = default;
            if (string.IsNullOrWhiteSpace(raw))
                return false;
            var t = raw.Trim();
            if (string.Equals(t, ActionCancel, StringComparison.OrdinalIgnoreCase))
            {
                action = RoleLeaveAction.Cancel;
                return true;
            }
            if (string.Equals(t, ActionComplete, StringComparison.OrdinalIgnoreCase))
            {
                action = RoleLeaveAction.Complete;
                return true;
            }
            if (string.Equals(t, ActionKeep, StringComparison.OrdinalIgnoreCase))
            {
                action = RoleLeaveAction.Keep;
                return true;
            }
            return false;
        }

        public static string ToToken(RoleLeaveAction action) =>
            action switch
            {
                RoleLeaveAction.Complete => ActionComplete,
                RoleLeaveAction.Keep => ActionKeep,
                _ => ActionCancel
            };
    }
}
