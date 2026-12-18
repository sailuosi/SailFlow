using System;
using sailflow.hosting;

namespace sailflow.utils
{
    /// <summary>
    /// 办理意见键探测：与轨/Task 写路径一致（DynamicVariables <c>sail.comment</c> 优先，Conditions comment）。
    /// </summary>
    public static class TrackComment
    {
        /// <summary>上下文是否携带非空意见（闸与写路径共用）。</summary>
        public static bool HasAny(FlowCommandContext context)
        {
            if (context == null)
                return false;

            if (context.DynamicVariables != null
                && context.DynamicVariables.TryGetValue(TrackContextKeys.SailComment, out var dyn)
                && !string.IsNullOrWhiteSpace(dyn))
                return true;

            if (context.Conditions == null)
                return false;

            if (context.Conditions.TryGetValue(TrackContextKeys.Comment, out var c)
                && !string.IsNullOrWhiteSpace(c))
                return true;

            if (context.Conditions.TryGetValue("Comment", out var c2)
                && !string.IsNullOrWhiteSpace(c2))
                return true;

            return false;
        }

        /// <summary>取意见正文：sail.comment → Conditions comment（与 ApplyTaskEnd / 轨 PickComment 对齐）。</summary>
        public static string Pick(FlowCommandContext context)
        {
            if (context == null)
                return null;

            if (context.DynamicVariables != null
                && context.DynamicVariables.TryGetValue(TrackContextKeys.SailComment, out var dyn)
                && !string.IsNullOrWhiteSpace(dyn))
                return dyn;

            if (context.Conditions != null
                && context.Conditions.TryGetValue(TrackContextKeys.Comment, out var cond)
                && !string.IsNullOrWhiteSpace(cond))
                return cond;

            if (context.Conditions != null
                && context.Conditions.TryGetValue("Comment", out var cond2)
                && !string.IsNullOrWhiteSpace(cond2))
                return cond2;

            return null;
        }
    }
}
