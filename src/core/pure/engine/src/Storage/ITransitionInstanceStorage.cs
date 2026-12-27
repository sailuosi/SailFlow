using System.Collections.Generic;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>
    /// 转移轨迹表（<see cref="TrackEntity"/> / <c>sf_track</c>）纯库交互（kit 首参、无状态）。
    /// 物理表名由 Manager/Router 解析后传入，Storage 不持分片策略。
    /// </summary>
    public interface ITransitionInstanceStorage
    {
        /// <summary>插入轨迹行；<paramref name="physicalTable"/> 非空时写入热分表。</summary>
        string Insert(SQLBuilder kit, TrackEntity entity, string physicalTable = null);

        /// <summary>从指定物理表按流程实例删除轨迹。</summary>
        void DeleteByProcessInstance(SQLBuilder kit, string physicalTable, string processInstanceId);

        /// <summary>按业务主键与流程列出工作项轨迹（目标为人工、子流程或会签，或目标活动为工作项），创建时间降序。</summary>
        IList<TrackEntity> ListWorkItemByBiz(
            SQLBuilder kit,
            string physicalTable,
            string bizPK,
            string processId);

        /// <summary>按业务主键、流程与目标活动类型列出轨迹，创建时间降序。</summary>
        IList<TrackEntity> ListByBizAndToActType(
            SQLBuilder kit,
            string physicalTable,
            string bizPK,
            string processId,
            short toActivityType);

        /// <summary>按业务主键、流程与流程实例列出轨迹，创建时间降序。</summary>
        IList<TrackEntity> ListByProcessInstance(
            SQLBuilder kit,
            string physicalTable,
            string bizPK,
            string processId,
            string processInstanceId);

        /// <summary>从指定物理表按源活动实例列出轨迹。</summary>
        IList<TrackEntity> ListByFromActivityInstance(
            SQLBuilder kit,
            string physicalTable,
            string fromActivityInstanceId);

        /// <summary>
        /// 撤回：将该源活动实例上被收回的办理标作废（<c>ti_rec_invalid=1</c>）。
        /// 命中发送连线、带 GroupKey 的 Transition/Opinion、无边 Run；改席与加签保留。
        /// </summary>
        int InvalidateOpinionTracksByFromActivityInstance(
            SQLBuilder kit,
            string physicalTable,
            string fromActivityInstanceId);

        /// <summary>
        /// ShowLatest：同实例同人同组的旧有效批示轨写入 <c>ti_superseded_by</c>=新轨 Id。
        /// </summary>
        int MarkSupersededByUserGroup(
            SQLBuilder kit,
            string physicalTable,
            string processInstanceId,
            string groupKey,
            string createdUserId,
            string newTrackId);

        /// <summary>从拆分节点出发的轨迹条数（默认表；非热分表路径）。</summary>
        int CountFromSplit(
            SQLBuilder kit,
            string processInstanceId,
            string splitActivityId,
            string splitActivityInstanceId);

        /// <summary>
        /// 网关拆分后有效目标活动（Join Track→AI；状态 ∈ Ready/Running/Completed/Suspended）。
        /// </summary>
        IList<ActivityInstanceEntity> ListValidActivitiesAfterGateway(
            SQLBuilder kit,
            string splitGatewayInstanceId);
    }
}
