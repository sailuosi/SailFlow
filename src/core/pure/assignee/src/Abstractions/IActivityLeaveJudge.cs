using sailflow.assignee;

namespace sailflow.assignee;

/// <summary>时刻 B：按 Type 判定能否流出。内置实现禁止 sealed。</summary>
public interface IActivityLeaveJudge
{
    /// <summary>策略 Type 码（与节点 leaveJudge@type 对应）。</summary>
    string Type { get; }

    /// <summary>判定当前席位/节点能否离开。</summary>
    LeaveJudgeResult CanLeave(LeaveJudgeContext ctx);
}
