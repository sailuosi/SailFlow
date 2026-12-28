using System;
using System.Collections.Generic;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.utils;

namespace sailflow.hooks
{
    /// <summary>Gate / Hook 上下文补办理人、现场字段与活动码。</summary>
    internal static class FlowHookContextFill
    {
        internal static void ApplyCommandFields(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            FlowHookContext ctx,
            FlowOperation operation)
        {
            if (ctx == null)
                return;

            ctx.Operation = operation;
            FillVerbScene(context, ctx);
            FillActivityIfMissing(sail, kit, ctx);
            FillAssigneeSign(sail, kit, ctx, operation);
            FillFission(sail, kit, context, ctx);
        }

        internal static void FillFission(
            SailClient sail,
            SQLBuilder kit,
            FlowCommandContext context,
            FlowHookContext ctx)
        {
            if (ctx == null || sail == null || kit == null)
                return;
            if (!string.IsNullOrWhiteSpace(context?.CohortId))
                ctx.CohortId = context.CohortId;
            if (context?.ItemDecisions != null && context.ItemDecisions.Count > 0)
            {
                ctx.ItemIds = string.Join(",", context.ItemDecisions
                    .Select(d => d?.ItemId)
                    .Where(id => !string.IsNullOrWhiteSpace(id)));
            }
            try
            {
                sailflow.run.FissionRuntime.FillHookProgress(sail, kit, ctx, null);
            }
            catch
            {
                // 非裂变或未建表不阻断 Hook
            }
        }

        internal static void FillVerbScene(FlowCommandContext context, FlowHookContext ctx)
        {
            if (ctx == null)
                return;

            var sheet = context?.ControlParameterSheet;
            ctx.SignForwardType = sheet?.SignForwardType;
            ctx.RejectMode = sheet?.RejectMode;
            ctx.Opinion = PickOpinion(context);
            FillTargets(context, ctx);
        }

        internal static void FillAssigneeSign(
            SailClient sail,
            SQLBuilder kit,
            FlowHookContext ctx,
            FlowOperation operation)
        {
            if (ctx == null)
                return;

            // Close 关整席：没有单一办理人
            if (operation == FlowOperation.Close
                || kit == null
                || string.IsNullOrWhiteSpace(ctx.TaskId))
            {
                ctx.SignId = null;
                ctx.SignName = null;
                return;
            }

            try
            {
                var task = sail.ManagerFactory.Tasks.GetTask(kit, ctx.TaskId.Trim());
                ctx.SignId = task?.SignId;
                ctx.SignName = task?.SignName;
            }
            catch
            {
                ctx.SignId = null;
                ctx.SignName = null;
            }
        }

        internal static void FillActivityIfMissing(SailClient sail, SQLBuilder kit, FlowHookContext ctx)
        {
            if (ctx == null || kit == null)
                return;
            if (!string.IsNullOrWhiteSpace(ctx.ActivityCode)
                && !string.IsNullOrWhiteSpace(ctx.ActivityInstanceId))
                return;
            if (string.IsNullOrWhiteSpace(ctx.ProcessInstanceId))
                return;

            try
            {
                ActivityInstanceEntity pick = null;
                if (!string.IsNullOrWhiteSpace(ctx.ActivityInstanceId))
                {
                    pick = sail.ManagerFactory.Activities.GetById(kit, ctx.ActivityInstanceId.Trim());
                }
                else if (!string.IsNullOrWhiteSpace(ctx.TaskId))
                {
                    var task = sail.ManagerFactory.Tasks.GetTask(kit, ctx.TaskId.Trim());
                    if (task != null && !string.IsNullOrWhiteSpace(task.ActivityInstanceId))
                    {
                        ctx.ActivityInstanceId ??= task.ActivityInstanceId;
                        pick = sail.ManagerFactory.Activities.GetById(kit, task.ActivityInstanceId);
                    }
                }

                if (pick == null)
                    return;

                ctx.ActivityId ??= pick.ActivityId;
                ctx.ActivityCode ??= pick.ActivityCode;
                ctx.ActivityInstanceId ??= pick.ActivityInstanceId;
            }
            catch
            {
                // 补码失败不阻断办理
            }
        }

        static string PickOpinion(FlowCommandContext context)
        {
            if (context == null)
                return null;
            if (context.Conditions != null
                && context.Conditions.TryGetValue(TrackContextKeys.Comment, out var comment)
                && !string.IsNullOrWhiteSpace(comment))
                return comment;
            if (context.DynamicVariables != null
                && context.DynamicVariables.TryGetValue(TrackContextKeys.SailComment, out var sailComment)
                && !string.IsNullOrWhiteSpace(sailComment))
                return sailComment;
            return context.Tips;
        }

        static void FillTargets(FlowCommandContext context, FlowHookContext ctx)
        {
            var next = context?.NextActivityPerformers;
            if (next == null || next.Count == 0)
                return;

            var activityIds = new List<string>();
            var userIds = new List<string>();
            var userNames = new List<string>();
            foreach (var kv in next)
            {
                if (!string.IsNullOrWhiteSpace(kv.Key))
                    activityIds.Add(kv.Key);
                if (kv.Value == null)
                    continue;
                foreach (var p in kv.Value)
                {
                    if (p == null || string.IsNullOrWhiteSpace(p.UserId))
                        continue;
                    userIds.Add(p.UserId);
                    userNames.Add(p.UserName ?? string.Empty);
                }
            }

            ctx.TargetActivityIds = activityIds.Count == 0 ? null : string.Join(",", activityIds);
            ctx.TargetUserIds = userIds.Count == 0 ? null : string.Join(",", userIds);
            ctx.TargetUserNames = userNames.Count == 0 ? null : string.Join(",", userNames);
        }
    }
}
