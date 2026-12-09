using System;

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
    /// <c>sf:roleLeave</c>：协办 / 知会离开策略（属性 <c>assist</c>/<c>inform</c>）。
    /// 缺省 assist=Cancel、inform=Keep；沟通参与者跟随 assist。
    /// </summary>
    public sealed class RoleLeavePolicy
    {
        /// <summary>
        /// ActionCancel。
        /// </summary>
        public const string ActionCancel = "Cancel";
        /// <summary>
        /// ActionComplete。
        /// </summary>
        public const string ActionComplete = "Complete";
        /// <summary>
        /// ActionKeep。
        /// </summary>
        public const string ActionKeep = "Keep";

        /// <summary>
        /// 获取或设置 Assist。
        /// </summary>
        public RoleLeaveAction Assist { get; init; } = RoleLeaveAction.Cancel;

        /// <summary>
        /// 获取或设置 Inform。
        /// </summary>
        public RoleLeaveAction Inform { get; init; } = RoleLeaveAction.Keep;

        /// <summary>
        /// 获取或设置 Default。
        /// </summary>
        public static RoleLeavePolicy Default { get; } = new();

        /// <summary>
        /// 解析属性；空 → 默认；单键非法值 → 该键回落默认（不抛）。
        /// 发布期严格校验见 <see cref="TryValidate"/>。
        /// </summary>
        public static RoleLeavePolicy Resolve(string assistAttr, string informAttr)
        {
            return new RoleLeavePolicy
            {
                Assist = !string.IsNullOrWhiteSpace(assistAttr) && TryParseActionToken(assistAttr, out var a)
                    ? a
                    : RoleLeaveAction.Cancel,
                Inform = !string.IsNullOrWhiteSpace(informAttr) && TryParseActionToken(informAttr, out var i)
                    ? i
                    : RoleLeaveAction.Keep
            };
        }

        /// <summary>
        /// 发布校验：出现的 assist/inform 必须为三态。
        /// 返回 null 表示通过；否则为人读错误文案。
        /// </summary>
        public static string TryValidate(string assistAttr, string informAttr)
        {
            if (!string.IsNullOrWhiteSpace(assistAttr)
                && !TryParseActionToken(assistAttr, out _))
                return "roleLeave.assist must be Cancel|Complete|Keep";

            if (!string.IsNullOrWhiteSpace(informAttr)
                && !TryParseActionToken(informAttr, out _))
                return "roleLeave.inform must be Cancel|Complete|Keep";

            return null;
        }

        /// <summary>
        /// ForAssist。
        /// </summary>
        public RoleLeaveAction ForAssist() => Assist;

        /// <summary>
        /// ForInform。
        /// </summary>
        public RoleLeaveAction ForInform() => Inform;

        /// <summary>
        /// TryParseActionToken。
        /// </summary>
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

        /// <summary>
        /// ToToken。
        /// </summary>
        public static string ToToken(RoleLeaveAction action) =>
            action switch
            {
                RoleLeaveAction.Complete => ActionComplete,
                RoleLeaveAction.Keep => ActionKeep,
                _ => ActionCancel
            };
    }
}
