using sailflow.assignee;

namespace sailflow.assignee.Builtin;

/// <summary>组内协办（人数/比例）+ 组间 AND/OR。禁止 sealed。</summary>
public class GroupCollaborateLeaveJudge : IActivityLeaveJudge
{
    public virtual string Type => LeaveJudgeTypeCodes.GroupCollaborate;

    public virtual LeaveJudgeResult CanLeave(LeaveJudgeContext ctx)
    {
        var config = ctx.Config;
        var seats = ctx.Request?.Seats;
        if (seats != null && seats.Count > 0)
        {
            if (seats.Any(s => s != null && s.Refused))
                return LeaveJudgeResult.NotPassed("AnyVeto", "Group countersign any refuse rejects the node.");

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
        if (children.Any(c => c != null && c.ApprovalStatus == (short)sailflow.utils.ApprovalStatusEnum.Refused))
            return LeaveJudgeResult.NotPassed("AnyVeto", "Group countersign any refuse rejects the node.");

        var groups = GroupLeaveHelper.GroupBy(children);
        return GroupLeaveHelper.CombineGroups(
            groups,
            g => GroupLeaveHelper.IsGroupCollaborateDone(g, config),
            g => GroupLeaveHelper.IsGroupCollaborateFailed(g, config),
            config);
    }
}
