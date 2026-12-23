using System.Collections.Generic;

namespace sailflow.utils
{
    /// <summary>
    /// 办理人角色（<c>sf_task.tk_assignee_role</c>）。
    /// 0=主办（流程推动人）；1=协办（参与+意见，无推进权）；2=知会（仅查看，无意见）。
    /// 详见 doc/sail/theme/专题-办理角色.md。
    /// </summary>
    public enum AssigneeRoleEnum : int
    {
        /// <summary>主办：流程推动人，拥有全部流转能力；库内 null 同此值。</summary>
        Host = 0,

        /// <summary>兼容旧名：等同 <see cref="Host"/>。</summary>
        Approver = 0,

        /// <summary>协办：可参与、发表意见；无节点推进权。沟通参与者亦落此码。</summary>
        Assist = 1,

        /// <summary>兼容旧名：等同 <see cref="Assist"/>（原沟通参与者）。</summary>
        Participant = 1,

        /// <summary>知会：仅查看 / 阅知；无权发表意见、无推进权。</summary>
        Inform = 2
    }

    /// <summary><see cref="AssigneeRoleEnum"/> 辅助。</summary>
    public static class AssigneeRoleHelper
    {
        /// <summary>null 或 0 均视为主办。</summary>
        public static bool IsHost(short? role) =>
            role == null || role == (short)AssigneeRoleEnum.Host;

        /// <summary>
        /// IsHost。
        /// </summary>
        public static bool IsHost(int? role) =>
            role == null || role == (int)AssigneeRoleEnum.Host;

        /// <summary>兼容旧名：等同 <see cref="IsHost(short?)"/>。</summary>
        public static bool IsApprover(short? role) => IsHost(role);

        /// <summary>
        /// IsApprover。
        /// </summary>
        public static bool IsApprover(int? role) => IsHost(role);

        /// <summary>
        /// IsAssist。
        /// </summary>
        public static bool IsAssist(short? role) =>
            role == (short)AssigneeRoleEnum.Assist;

        /// <summary>
        /// IsAssist。
        /// </summary>
        public static bool IsAssist(int? role) =>
            role == (int)AssigneeRoleEnum.Assist;

        /// <summary>兼容旧名：等同 <see cref="IsAssist(short?)"/>。</summary>
        public static bool IsParticipant(short? role) => IsAssist(role);

        /// <summary>
        /// IsParticipant。
        /// </summary>
        public static bool IsParticipant(int? role) => IsAssist(role);

        /// <summary>
        /// IsInform。
        /// </summary>
        public static bool IsInform(short? role) =>
            role == (short)AssigneeRoleEnum.Inform;

        /// <summary>
        /// IsInform。
        /// </summary>
        public static bool IsInform(int? role) =>
            role == (int)AssigneeRoleEnum.Inform;

        /// <summary>是否可推进节点（通过/驳回/退回等）；仅主办。</summary>
        public static bool CanAdvance(short? role) => IsHost(role);

        /// <summary>
        /// CanAdvance。
        /// </summary>
        public static bool CanAdvance(int? role) => IsHost(role);

        /// <summary>是否可发表意见；主办与协办。</summary>
        public static bool CanComment(short? role) => IsHost(role) || IsAssist(role);

        /// <summary>
        /// CanComment。
        /// </summary>
        public static bool CanComment(int? role) => IsHost(role) || IsAssist(role);

        /// <summary>是否进入 Leave / Seat 投影；仅主办。</summary>
        public static bool EntersLeaveSeats(short? role) => IsHost(role);

        /// <summary>
        /// EntersLeaveSeats。
        /// </summary>
        public static bool EntersLeaveSeats(int? role) => IsHost(role);

        /// <summary>
        /// AndSplitMI 拆实例只用主办：null/0 保留，协办/知会/未知值丢掉。无戳旧袋全部保留。
        /// </summary>
        public static PerformerList HostPerformers(IEnumerable<Performer>? source)
        {
            var list = new PerformerList();
            if (source == null)
                return list;
            foreach (var p in source)
            {
                if (p == null)
                    continue;
                if (IsHost(p.AssigneeRole))
                    list.Add(p);
            }
            return list;
        }
    }
}
