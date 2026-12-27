using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data;
using sailflow.data;
using sailflow.hub.Localize;
using sailflow.hub.Resource;
using sailflow.assignee;
using sailflow.utils;
using sailflow.hooks;
using sailflow.xml;
using sailflow.result;
using sailflow.hosting;
using sailflow.log;
using sailflow.run;
using sailflow.factory;

namespace sailflow.data;

/// <summary>
/// 转移轨迹业务门面：创建/查询 <see cref="TrackEntity"/>（表 <c>sf_track</c>），记录节点间流转与条件解析结果。
/// 汇聚指定支判定等会消费 Track.TransitionId；物理表可热分片，表名由 Router 解析。
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="sailflow.storage.ITransitionInstanceStorage"/>。
/// </summary>
public interface ITransitionInstanceManager
{
    /// <summary>组装节点间转移轨迹，写入转移类型、飞行类型与条件解析结果（不落库）。</summary>
    TrackEntity CreateTransitionInstanceObject( ProcessInstanceEntity processInstance, string transitionId, ActivityInstanceEntity fromActivityInstance, ActivityInstanceEntity toActivityInstance, TransitionTypeEnum transitionType, TransitionFlyingTypeEnum flyingType, FlowCommandContext context, byte conditionParseResult);

    /// <summary>插入转移轨迹，返回主键（共用事务 kit）。</summary>
    string Insert(SQLBuilder kit, TrackEntity entity);

    /// <summary>取流向结束节点的一条转移轨迹（自开连接）。</summary>
    TrackEntity GetEndTransition(string bizChannel, string bizPK, string processId);

    /// <summary>取最近一条流向办理节点的转移轨迹（自开连接）。</summary>
    TrackEntity GetLastTaskTransition(string bizChannel, string bizPK, string processId);

    /// <summary>取最近一条流向办理节点的转移轨迹（共用事务 kit）。</summary>
    TrackEntity GetLastTaskTransition(SQLBuilder kit, string bizChannel, string bizPK, string processId);

    /// <summary>取流向办理节点的转移轨迹（自开连接）。</summary>
    IEnumerable<TrackEntity> GetWorkItemTransitonInstance(string bizPK, string processId);

    /// <summary>取流向办理节点的转移轨迹（共用事务 kit）。</summary>
    IEnumerable<TrackEntity> GetWorkItemTransitonInstance( SQLBuilder kit, string bizPK, string processId);

    /// <summary>按目标节点类型取转移轨迹（自开连接）。</summary>
    IEnumerable<TrackEntity> GetTransitonInstance( string bizPK, string processId, ActivityTypeEnum toActivityType);

    /// <summary>按目标节点类型取转移轨迹（共用事务 kit）。</summary>
    IEnumerable<TrackEntity> GetTransitonInstance( SQLBuilder kit, string bizPK, string processId, ActivityTypeEnum toActivityType);

    /// <summary>取该版本当前流程实例的转移轨迹（自开连接）。</summary>
    IEnumerable<TrackEntity> GetTransitionInstanceList( string bizPK, string processId, string version);

    /// <summary>按流程实例取转移轨迹（自开连接）。</summary>
    IEnumerable<TrackEntity> GetTransitionInstanceListByProcessInstance( string bizPK, string processId, string processInstanceId);

    /// <summary>按流程实例取转移轨迹（共用事务 kit）。</summary>
    IEnumerable<TrackEntity> GetTransitionInstanceListByProcessInstance( SQLBuilder kit, string bizPK, string processId, string processInstanceId);

    /// <summary>批示墙：带 GroupKey 且未盖替（SupersededById 空）的痕迹；含发送带组与 Opinion。</summary>
    IEnumerable<TrackEntity> GetOpinionWallTracks(string bizPK, string processId, string processInstanceId);

    /// <summary>批示墙：带分组且未被盖替的痕迹（共用事务 kit）。</summary>
    IEnumerable<TrackEntity> GetOpinionWallTracks(SQLBuilder kit, string bizPK, string processId, string processInstanceId);

    /// <summary>撤回：作废源活动实例上带 GroupKey 的批示轨（墙仍显示并标已撤回）。</summary>
    int InvalidateOpinionTracksByFromActivityInstance(SQLBuilder kit, string processId, string fromActivityInstanceId);

    /// <summary>
    /// 直写纯批示（不推进流程）：Insert <c>TrackKind=Opinion</c>，GroupKey 必填，挂源活动实例。
    /// </summary>
    string InsertOpinionTrack(
        SQLBuilder kit,
        ProcessInstanceEntity processInstance,
        ActivityInstanceEntity activityInstance,
        FlowCommandContext context,
        string groupKey,
        string groupTitle = null);

    /// <summary>
    /// 无连线办理痕迹：from/to 挂同一活动，TransitionType 空。Kind 为 Assignee / Lifecycle / Copyto，或流转族未离岗的 Transition。
    /// </summary>
    string InsertCommandTrack(
        SQLBuilder kit,
        ProcessInstanceEntity processInstance,
        ActivityInstanceEntity activityInstance,
        FlowCommandContext context,
        string trackKind,
        string verbId = null,
        string targetsJson = null);

    /// <summary>取从该节点令牌转出后到达的目标节点令牌（自开连接）。</summary>
    IList<ActivityInstanceEntity> GetTargetActivityInstanceList(string fromActivityInstanceId);

    /// <summary>取从该节点令牌转出后到达的目标节点令牌（共用事务 kit）。</summary>
    IList<ActivityInstanceEntity> GetTargetActivityInstanceList(SQLBuilder kit, string fromActivityInstanceId);
}
