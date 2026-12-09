using System.Collections.Generic;
using mooSQL.data;

namespace sailflow.storage
{
    /// <summary>
    /// Pick 自选落库仓纯库（kit 首参；表 <c>sf_picked_assignee</c> 由宿主具化）。
    /// 与 <see cref="IPreselectAssigneeStorage"/> <b>分表</b>。覆盖写入语义下 Clear/Replace 为物理删。
    /// 键含 <c>assigneeRole</c>（0/1/2），避免三角色串仓。
    /// </summary>
    public interface IPickedAssigneeStorage
    {
        /// <summary>按流程实例、活动与 <c>assigneeRole</c>（0 主办 / 1 协办 / 2 知会）列出自选行。与预选仓分表。</summary>
        IReadOnlyList<AssigneeItemRow> ListByActivity(
            SQLBuilder kit,
            string processInstanceId,
            string activityId,
            int assigneeRole);

        /// <summary>按流程实例、活动与 <c>assigneeRole</c> 物理删除后整批写入，覆盖该角色自选仓。与预选仓分表。</summary>
        void ReplaceByActivity(
            SQLBuilder kit,
            string processInstanceId,
            string activityId,
            int assigneeRole,
            IReadOnlyList<AssigneeItemRow> rows);

        /// <summary>按流程实例、活动与 <c>assigneeRole</c> 物理删除该角色自选行。与预选仓分表。</summary>
        void ClearByActivity(
            SQLBuilder kit,
            string processInstanceId,
            string activityId,
            int assigneeRole);

        /// <summary>按流程实例与活动物理删除全部角色的自选行。与预选仓分表。</summary>
        void ClearAllRolesByActivity(SQLBuilder kit, string processInstanceId, string activityId);
    }
}
