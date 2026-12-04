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
        IReadOnlyList<AssigneeItemRow> ListByActivity(
            SQLBuilder kit,
            string processInstanceId,
            string activityId,
            int assigneeRole);

        void ReplaceByActivity(
            SQLBuilder kit,
            string processInstanceId,
            string activityId,
            int assigneeRole,
            IReadOnlyList<AssigneeItemRow> rows);

        void ClearByActivity(
            SQLBuilder kit,
            string processInstanceId,
            string activityId,
            int assigneeRole);

        void ClearAllRolesByActivity(SQLBuilder kit, string processInstanceId, string activityId);
    }
}
