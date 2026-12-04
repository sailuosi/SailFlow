using sailflow.utils;

namespace sailflow.assignee.Builtin;

/// <summary>
/// Mode=Pick（及 Preselect 回落入参）时从请求取人。
/// 优先按 <c>TargetRole</c> 读 <c>NextActivityRolePerformers</c>；缺省回落 <c>NextActivityPerformers</c>（主办）。
/// </summary>
public static class PickInputPerformers
{
    public static PerformerList FromRequest(AssigneeResolveContext ctx)
    {
        var list = new PerformerList();
        if (ctx == null)
            return list;

        var activityId = ctx.ActivityId;
        if (string.IsNullOrEmpty(activityId))
            return list;

        var role = ctx.Request?.TargetRole ?? (int)AssigneeRoleEnum.Host;
        var roleMap = ctx.Request?.NextActivityRolePerformers;
        if (roleMap != null
            && roleMap.TryGetValue(activityId, out var byRole)
            && byRole != null
            && byRole.TryGetValue(role, out var rolePerformers)
            && rolePerformers != null)
        {
            foreach (var p in rolePerformers)
                list.Add(p);
            return list;
        }

        // 非主办且无角色袋：不回落旧袋，避免协办/知会误用主办人选
        if (!AssigneeRoleHelper.IsHost(role))
            return list;

        var map = ctx.NextActivityPerformers ?? ctx.Request?.NextActivityPerformers;
        if (map == null || !map.TryGetValue(activityId, out var performers) || performers == null)
            return list;

        foreach (var p in performers)
            list.Add(p);
        return list;
    }
}
