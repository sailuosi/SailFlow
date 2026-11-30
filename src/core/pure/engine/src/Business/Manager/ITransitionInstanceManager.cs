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

/// <summary>契约 · TransitionInstanceManager（实现位于 sailflow.runtime）。</summary>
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
    /// 该活动实例是否已有有效纯批示（<c>TrackKind=Opinion</c> 且带 GroupKey）。
    /// 用于路径 B：预写后再发送时发送轨不再带 GroupKey。
    /// </summary>
    bool HasActiveOpinionTrack(SQLBuilder kit, string processId, string fromActivityInstanceId, string groupKey = null);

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
