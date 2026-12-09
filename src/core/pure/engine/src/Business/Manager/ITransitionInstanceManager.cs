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
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="ITransitionInstanceStorage"/>。
/// </summary>
public interface ITransitionInstanceManager
{
    TrackEntity CreateTransitionInstanceObject( ProcessInstanceEntity processInstance, string transitionId, ActivityInstanceEntity fromActivityInstance, ActivityInstanceEntity toActivityInstance, TransitionTypeEnum transitionType, TransitionFlyingTypeEnum flyingType, FlowCommandContext context, byte conditionParseResult);

    string Insert(SQLBuilder kit, TrackEntity entity);

    TrackEntity GetEndTransition(string bizChannel, string bizPK, string processId);

    TrackEntity GetLastTaskTransition(string bizChannel, string bizPK, string processId);

    IEnumerable<TrackEntity> GetWorkItemTransitonInstance(string bizPK, string processId);

    IEnumerable<TrackEntity> GetWorkItemTransitonInstance( SQLBuilder kit, string bizPK, string processId);

    IEnumerable<TrackEntity> GetTransitonInstance( string bizPK, string processId, ActivityTypeEnum toActivityType);

    IEnumerable<TrackEntity> GetTransitonInstance( SQLBuilder kit, string bizPK, string processId, ActivityTypeEnum toActivityType);

    IEnumerable<TrackEntity> GetTransitionInstanceList( string bizPK, string processId, string version);

    IEnumerable<TrackEntity> GetTransitionInstanceListByProcessInstance( string bizPK, string processId, string processInstanceId);

    IEnumerable<TrackEntity> GetTransitionInstanceListByProcessInstance( SQLBuilder kit, string bizPK, string processId, string processInstanceId);

    /// <summary>批示墙：带 GroupKey 且未盖替（SupersededById 空）的痕迹；含发送带组与 Opinion。</summary>
    IEnumerable<TrackEntity> GetOpinionWallTracks(string bizPK, string processId, string processInstanceId);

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

    IList<ActivityInstanceEntity> GetTargetActivityInstanceList(string fromActivityInstanceId);

    IList<ActivityInstanceEntity> GetTargetActivityInstanceList(SQLBuilder kit, string fromActivityInstanceId);
}
