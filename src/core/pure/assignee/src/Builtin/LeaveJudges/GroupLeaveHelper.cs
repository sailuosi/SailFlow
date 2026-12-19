using sailflow.assignee;
using sailflow.data;
using sailflow.utils;

namespace sailflow.assignee.Builtin;

/// <summary>按 GroupId 分组完成判定；空 GroupId 归入同一默认组。组间见 R7（And/Or/Count/Rate）。</summary>
public static class GroupLeaveHelper
{
    public const string DefaultGroupKey = "_";

    public static string GroupKeyOf(ActivityInstanceEntity child) =>
        string.IsNullOrWhiteSpace(child?.GroupId) ? DefaultGroupKey : child.GroupId.Trim();

    public static string GroupKeyOfSeat(LeaveSeatSnapshot? seat) =>
        string.IsNullOrWhiteSpace(seat?.GroupId) ? DefaultGroupKey : seat.GroupId.Trim();

    public static IReadOnlyDictionary<string, List<LeaveSeatSnapshot>> GroupSeats(
        IList<LeaveSeatSnapshot>? seats)
    {
        var map = new Dictionary<string, List<LeaveSeatSnapshot>>(StringComparer.OrdinalIgnoreCase);
        if (seats == null)
            return map;
        foreach (var s in seats)
        {
            if (s == null)
                continue;
            var key = GroupKeyOfSeat(s);
            if (!map.TryGetValue(key, out var list))
            {
                list = new List<LeaveSeatSnapshot>();
                map[key] = list;
            }
            list.Add(s);
        }
        return map;
    }

    public static bool IsGroupCollaborateSeatsDone(IList<LeaveSeatSnapshot> group, ConfigPair? config)
    {
        if (group == null || group.Count == 0)
            return false;
        var leave = MiPassRateHelper.EvaluateGroupSeats(group, config);
        return string.Equals(leave.Decision, LeaveDecisions.Passed, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsGroupCollaborateSeatsFailed(IList<LeaveSeatSnapshot> group, ConfigPair? config)
    {
        if (group == null || group.Count == 0)
            return true;
        var leave = MiPassRateHelper.EvaluateGroupSeats(group, config);
        return string.Equals(leave.Decision, LeaveDecisions.NotPassed, StringComparison.OrdinalIgnoreCase);
    }

    public static IReadOnlyDictionary<string, List<ActivityInstanceEntity>> GroupBy(
        IList<ActivityInstanceEntity> children)
    {
        var map = new Dictionary<string, List<ActivityInstanceEntity>>(StringComparer.OrdinalIgnoreCase);
        if (children == null)
            return map;
        foreach (var c in children)
        {
            var key = GroupKeyOf(c);
            if (!map.TryGetValue(key, out var list))
            {
                list = new List<ActivityInstanceEntity>();
                map[key] = list;
            }
            list.Add(c);
        }
        return map;
    }

    public static bool IsGroupJoinAnd(ConfigPair? config)
    {
        var join = ConfigPairParams.GetString(config, "groupJoin", "And") ?? "And";
        return !string.Equals(join, "Or", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>组内抢办：组内任一人 Agreed → 组完成。</summary>
    public static bool IsGroupRaceDone(IList<ActivityInstanceEntity> group)
    {
        if (group == null || group.Count == 0)
            return false;
        return group.Any(a => a.ApprovalStatus == (short)ApprovalStatusEnum.Agreed);
    }

    public static bool IsGroupRaceFailed(IList<ActivityInstanceEntity> group)
    {
        if (group == null || group.Count == 0)
            return true;
        return group.All(a => a.ApprovalStatus == (short)ApprovalStatusEnum.Refused);
    }

    /// <summary>扁节点席位：组内任一人同意 → 组完成。</summary>
    public static bool IsGroupRaceSeatsDone(IList<LeaveSeatSnapshot> group) =>
        group != null && group.Count > 0 && group.Any(s => s.Agreed);

    public static bool IsGroupRaceSeatsFailed(IList<LeaveSeatSnapshot> group)
    {
        if (group == null || group.Count == 0)
            return true;
        if (group.Any(s => s.Agreed))
            return false;
        // 仍有未结清席 → 未失败
        if (group.Any(s => !s.Refused && !s.ClosedOrCancelled && !s.Abstain))
            return false;
        return group.All(s => s.Refused || s.ClosedOrCancelled || s.Abstain);
    }

    /// <summary>组内协办：组内按人数或比例（缺省全员同意）+ vetoPolicy。</summary>
    public static bool IsGroupCollaborateDone(IList<ActivityInstanceEntity> group, ConfigPair? config)
    {
        if (group == null || group.Count == 0)
            return false;
        var seats = LeaveSeatProjector.FromChildActivities(group);
        return IsGroupCollaborateSeatsDone(seats, config);
    }

    public static bool IsGroupCollaborateFailed(IList<ActivityInstanceEntity> group, ConfigPair? config)
    {
        if (group == null || group.Count == 0)
            return true;
        var seats = LeaveSeatProjector.FromChildActivities(group);
        return IsGroupCollaborateSeatsFailed(seats, config);
    }

    /// <summary>队长：关卡身份（默认 Leader）任一人同意 → 组完成（R8：组员可办但不单独使组完成）。</summary>
    public static bool IsCaptainGroupDone(IList<ActivityInstanceEntity> group, string[] gateRoles)
    {
        if (group == null || group.Count == 0)
            return false;
        var roles = gateRoles is { Length: > 0 } ? gateRoles : new[] { GroupRoles.Leader };
        var gates = group.Where(a => RoleMatches(a.GroupRole, roles)).ToList();
        if (gates.Count == 0)
        {
            // 无关卡身份时回落：任一人同意（避免卡死）
            return group.Any(a => a.ApprovalStatus == (short)ApprovalStatusEnum.Agreed);
        }
        return gates.Any(a => a.ApprovalStatus == (short)ApprovalStatusEnum.Agreed);
    }

    public static bool IsCaptainGroupFailed(IList<ActivityInstanceEntity> group, string[] gateRoles)
    {
        if (group == null || group.Count == 0)
            return true;
        var roles = gateRoles is { Length: > 0 } ? gateRoles : new[] { GroupRoles.Leader };
        var gates = group.Where(a => RoleMatches(a.GroupRole, roles)).ToList();
        if (gates.Count == 0)
            return group.All(a => a.ApprovalStatus == (short)ApprovalStatusEnum.Refused);
        return gates.All(a => a.ApprovalStatus == (short)ApprovalStatusEnum.Refused);
    }

    /// <summary>扁节点席位队长：关卡身份同意 → 组完成。</summary>
    public static bool IsCaptainSeatsDone(IList<LeaveSeatSnapshot> group, string[] gateRoles)
    {
        if (group == null || group.Count == 0)
            return false;
        var roles = gateRoles is { Length: > 0 } ? gateRoles : new[] { GroupRoles.Leader };
        var gates = group.Where(s => RoleMatches(s.GroupRole, roles)).ToList();
        if (gates.Count == 0)
            return group.Any(s => s.Agreed);
        return gates.Any(s => s.Agreed);
    }

    public static bool IsCaptainSeatsFailed(IList<LeaveSeatSnapshot> group, string[] gateRoles)
    {
        if (group == null || group.Count == 0)
            return true;
        var roles = gateRoles is { Length: > 0 } ? gateRoles : new[] { GroupRoles.Leader };
        var gates = group.Where(s => RoleMatches(s.GroupRole, roles)).ToList();
        var focus = gates.Count > 0 ? gates : group.ToList();
        if (focus.Any(s => s.Agreed))
            return false;
        if (focus.Any(s => !s.Refused && !s.ClosedOrCancelled && !s.Abstain))
            return false;
        return focus.All(s => s.Refused || s.ClosedOrCancelled || s.Abstain);
    }

    public static string[] ParseGateRoles(ConfigPair? config)
    {
        var arr = ConfigPairParams.GetStringArray(config, "gateRoles");
        return arr.Length > 0 ? arr : new[] { GroupRoles.Leader };
    }

    /// <summary>组间合并（R7）：优先 groupCompleteCount/Rate；否则 groupJoin And/Or（默认 And）。</summary>
    public static LeaveJudgeResult CombineGroups<T>(
        IReadOnlyDictionary<string, List<T>> groups,
        Func<List<T>, bool> isDone,
        Func<List<T>, bool> isFailed,
        ConfigPair? config)
    {
        if (groups.Count == 0)
            return LeaveJudgeResult.Waiting("NoGroups", "No grouped children.");

        var doneCount = 0;
        var failedCount = 0;
        foreach (var g in groups.Values)
        {
            if (isDone(g))
                doneCount++;
            else if (isFailed(g))
                failedCount++;
        }

        var total = groups.Count;
        var needCount = ConfigPairParams.GetFloat(config, "groupCompleteCount");
        var needRate = ConfigPairParams.GetFloat(config, "groupCompleteRate");

        float threshold;
        string mode;
        if (needCount != null)
        {
            threshold = needCount.Value;
            mode = "GroupCount";
        }
        else if (needRate != null)
        {
            threshold = (float)Math.Ceiling(needRate.Value * total);
            mode = "GroupRate";
        }
        else if (!IsGroupJoinAnd(config))
        {
            threshold = 1;
            mode = "GroupOr";
        }
        else
        {
            threshold = total;
            mode = "GroupAnd";
        }

        if (doneCount >= threshold)
            return LeaveJudgeResult.Passed(mode, $"Done groups {doneCount}/{total} (need {threshold}).");

        // 剩余未决组即使全失败也达不到阈值 → NotPassed
        var pending = total - doneCount - failedCount;
        if (doneCount + pending < threshold)
            return LeaveJudgeResult.NotPassed(mode + "Failed",
                $"Cannot reach {threshold} groups (done {doneCount}, failed {failedCount}, total {total}).");

        return LeaveJudgeResult.Waiting(mode + "Pending",
            $"Done {doneCount}/{total} groups (need {threshold}).");
    }

    /// <summary>兼容旧调用：bool joinAnd。</summary>
    public static LeaveJudgeResult CombineGroups(
        IReadOnlyDictionary<string, List<ActivityInstanceEntity>> groups,
        Func<List<ActivityInstanceEntity>, bool> isDone,
        Func<List<ActivityInstanceEntity>, bool> isFailed,
        bool joinAnd)
    {
        var cfg = new ConfigPair
        {
            Type = "_",
            Params = new Dictionary<string, object?>
            {
                ["groupJoin"] = joinAnd ? "And" : "Or"
            }
        };
        return CombineGroups(groups, isDone, isFailed, cfg);
    }

    private static bool RoleMatches(string? role, string[] gateRoles)
    {
        var r = string.IsNullOrWhiteSpace(role) ? GroupRoles.Member : role.Trim();
        return gateRoles.Any(g => string.Equals(g, r, StringComparison.OrdinalIgnoreCase));
    }
}
