using sailflow.utils;

namespace sailflow.assignee.Builtin;

/// <summary>
/// Mode=Pick（及 Preselect 回落入参）时从请求取人。
/// 优先按 <c>TargetRole</c> 读 <c>NextActivityRolePerformers</c>；
/// 否则从 <c>NextActivityPerformers</c> 按 <c>Performer.AssigneeRole</c> 分席：
/// 主办收 null/0，协办收 1，知会收 2；未知值不收录。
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

        var map = ctx.NextActivityPerformers ?? ctx.Request?.NextActivityPerformers;
        if (map == null || !map.TryGetValue(activityId, out var performers) || performers == null)
            return list;

        foreach (var p in performers)
        {
            if (p == null)
                continue;
            if (MatchesTargetRole(p.AssigneeRole, role))
                list.Add(p);
        }

        return list;
    }

    /// <summary>
    /// 入参戳是否属于本次 TargetRole。
    /// 主办：null/0；协办：1；知会：2；其它未知值一律不匹配。
    /// </summary>
    public static bool MatchesTargetRole(int? performerRole, int targetRole)
    {
        if (AssigneeRoleHelper.IsHost(targetRole))
            return AssigneeRoleHelper.IsHost(performerRole);
        if (AssigneeRoleHelper.IsAssist(targetRole))
            return AssigneeRoleHelper.IsAssist(performerRole);
        if (AssigneeRoleHelper.IsInform(targetRole))
            return AssigneeRoleHelper.IsInform(performerRole);
        return false;
    }
}
