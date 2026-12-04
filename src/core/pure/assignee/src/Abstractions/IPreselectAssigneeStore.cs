using sailflow.utils;

namespace sailflow.assignee;

/// <summary>
/// 实例级预选办理人仓（按流程实例 + 活动定义 Id + 办理角色）。
/// 表与 SQL 在宿主具化；Resolver 只读 <see cref="Load"/>。
/// </summary>
public interface IPreselectAssigneeStore
{
    /// <summary>
    /// 读取某节点某角色预选办理人；无数据返回空列表（勿返回 null）。
    /// <paramref name="assigneeRole"/>：0 主办 / 1 协办 / 2 知会。
    /// </summary>
    PerformerList Load(string processInstanceId, string activityId, int assigneeRole = 0);

    /// <summary>整节点按角色覆盖写入（先清该角色后插）。</summary>
    void Replace(
        string processInstanceId,
        string activityId,
        PerformerList performers,
        int assigneeRole = 0);

    /// <summary>清除某节点某角色预选。</summary>
    void Clear(string processInstanceId, string activityId, int assigneeRole = 0);

    /// <summary>清除某节点全部角色预选。</summary>
    void ClearAllRoles(string processInstanceId, string activityId);
}
