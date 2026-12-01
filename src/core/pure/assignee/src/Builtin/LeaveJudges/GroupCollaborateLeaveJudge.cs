using sailflow.assignee;

namespace sailflow.assignee.Builtin;

/// <summary>
/// 组内协办（人数/比例 + vetoPolicy）+ 组间 AND/OR。
/// vetoPolicy 仅作用组内；组间由 groupJoin / groupComplete* 合并（Any 一拒否组，不否整节点）。
/// 禁止 sealed。
/// </summary>
public class GroupCollaborateLeaveJudge : IActivityLeaveJudge
{
    public virtual string Type => LeaveJudgeTypeCodes.GroupCollaborate;

    public virtual LeaveJudgeResult CanLeave(LeaveJudgeContext ctx)
    {
        // 非法 veto 在组内 EvaluateGroupSeats 抛 LeaveConfigInvalid
        _ = VetoPolicyCodes.ResolveOrThrow(ConfigPairParams.GetString(ctx.Config, "vetoPolicy"));

        var config = ctx.Config;
        var seats = ctx.Request?.Seats;
        if (seats != null && seats.Count > 0)
        {
            var seatGroups = GroupLeaveHelper.GroupSeats(seats);
            return GroupLeaveHelper.CombineGroups(
                seatGroups,
                g => GroupLeaveHelper.IsGroupCollaborateSeatsDone(g, config),
                g => GroupLeaveHelper.IsGroupCollaborateSeatsFailed(g, config),
                config);
        }

        var children = ctx.Request?.ChildActivityInstances;
        if (children == null || children.Count == 0)
            return LeaveJudgeResult.Waiting("NoChildren", "GroupCollaborate needs MI children.");

        var groups = GroupLeaveHelper.GroupBy(children);
        return GroupLeaveHelper.CombineGroups(
            groups,
            g => GroupLeaveHelper.IsGroupCollaborateDone(g, config),
            g => GroupLeaveHelper.IsGroupCollaborateFailed(g, config),
            config);
    }
}
