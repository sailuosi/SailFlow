using sailflow.assignee;

namespace sailflow.assignee.Builtin;

/// <summary>组内抢办 + 组间 AND/OR（Params.groupJoin）。禁止 sealed。</summary>
public class GroupRaceLeaveJudge : IActivityLeaveJudge
{
    public virtual string Type => LeaveJudgeTypeCodes.GroupRace;

    public virtual LeaveJudgeResult CanLeave(LeaveJudgeContext ctx)
    {
        // 扁节点同 AI 多 Task：席位优先（与 Race / GroupCollaborate 一致）
        var seats = ctx.Request?.Seats;
        if (seats != null && seats.Count > 0)
        {
            var seatGroups = GroupLeaveHelper.GroupSeats(seats);
            return GroupLeaveHelper.CombineGroups(
                seatGroups,
                GroupLeaveHelper.IsGroupRaceSeatsDone,
                GroupLeaveHelper.IsGroupRaceSeatsFailed,
                ctx.Config);
        }

        var children = ctx.Request?.ChildActivityInstances;
        if (children == null || children.Count == 0)
            return LeaveJudgeResult.Waiting("NoChildren", "GroupRace needs seats or MI children.");

        var groups = GroupLeaveHelper.GroupBy(children);
        return GroupLeaveHelper.CombineGroups(
            groups,
            GroupLeaveHelper.IsGroupRaceDone,
            GroupLeaveHelper.IsGroupRaceFailed,
            ctx.Config);
    }
}
