using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>
    /// 活动实例表纯库交互（kit 首参、无状态）。
    /// 更新约定：按主键改单实体时用 <see cref="Update"/>（未改列传 null，依赖 IgnoreNull）；
    /// 非主键或多条件复合 where（如状态 CAS）走 <see cref="UpdateState"/> / <see cref="EndState"/> / <see cref="CancelOpen"/> 等专用 API。
    /// </summary>
    public interface IActivityInstanceStorage
    {
        /// <summary>按主键读取活动实例。</summary>
        ActivityInstanceEntity GetById(SQLBuilder kit, string activityInstanceId);

        /// <summary>按主键批量读取活动实例。</summary>
        IList<ActivityInstanceEntity> ListByIds(SQLBuilder kit, IEnumerable<string> activityInstanceIds);

        /// <summary>按主键异步读取活动实例。</summary>
        Task<ActivityInstanceEntity> GetByIdAsync(
            SQLBuilder kit,
            string activityInstanceId,
            CancellationToken cancellationToken = default);

        /// <summary>按流程实例列出活动，创建时间升序。</summary>
        IList<ActivityInstanceEntity> ListByProcessInstance(SQLBuilder kit, string processInstanceId);

        /// <summary>按流程实例与活动取创建时间最新的一条。</summary>
        ActivityInstanceEntity GetLatestByProcessInstanceActivity(
            SQLBuilder kit,
            string processInstanceId,
            string activityId);

        /// <summary>运行中流程下，按业务主键、流程与活动列出活动实例。</summary>
        IList<ActivityInstanceEntity> ListByRunningProcessBizProcessActivity(
            SQLBuilder kit,
            string bizPK,
            string processId,
            string activityId);

        /// <summary>运行中流程的指定版本与活动上，列出就绪或运行中的活动实例。</summary>
        IList<ActivityInstanceEntity> ListReadyOrRunningByRunningProcessVersionActivity(
            SQLBuilder kit,
            string processId,
            string version,
            string activityId);

        /// <summary>按流程实例、活动与状态列出，创建时间降序。</summary>
        IList<ActivityInstanceEntity> ListByProcessInstanceActivityState(
            SQLBuilder kit,
            string processInstanceId,
            string activityId,
            short activityState);

        /// <summary>运行中流程下，按业务主键与流程列出已办结活动。</summary>
        IList<ActivityInstanceEntity> ListCompletedByRunningProcessBizProcess(
            SQLBuilder kit,
            string bizPK,
            string processId);

        /// <summary>按流程实例与活动列出已办结活动，结束时间降序。</summary>
        IList<ActivityInstanceEntity> ListCompletedByProcessInstanceActivity(
            SQLBuilder kit,
            string processInstanceId,
            string activityId);

        /// <summary>按任务主键联查所属活动实例。</summary>
        IList<ActivityInstanceEntity> ListByTaskJoin(SQLBuilder kit, string taskId);

        /// <summary>运行中流程的指定版本下，按业务主键列出就绪或运行中的活动。</summary>
        IList<ActivityInstanceEntity> ListRunningReadyByBizProcessVersion(
            SQLBuilder kit,
            string bizPK,
            string processId,
            string version);

        /// <summary>同 <see cref="ListRunningReadyByBizProcessVersion"/>，异步。</summary>
        Task<IList<ActivityInstanceEntity>> ListRunningReadyByBizProcessVersionAsync(
            SQLBuilder kit,
            string bizPK,
            string processId,
            string version,
            CancellationToken cancellationToken = default);

        /// <summary>运行中流程下，按主活动实例列出已办结的多实例子节点。</summary>
        IList<ActivityInstanceEntity> ListCompletedMultipleInstanceByMain(
            SQLBuilder kit,
            string mainActivityInstanceId);

        /// <summary>
        /// MI 已办结子节点：MainAct + CompleteOrder + Completed，按 CreatedDateTime 降序取首。
        /// </summary>
        ActivityInstanceEntity GetCompletedMiChildByMainAndOrder(
            SQLBuilder kit,
            string mainActivityInstanceId,
            float completeOrder);

        /// <summary>按流程实例与活动列出已办结活动，结束时间降序。</summary>
        IList<ActivityInstanceEntity> ListCompletedByProcessInstanceActivityOrderByEndedDesc(
            SQLBuilder kit,
            string processInstanceId,
            string activityId);

        /// <summary>按主活动实例与流程实例列出多实例子节点；<paramref name="activityState"/> 有值时再按状态过滤，按完成顺序排序。</summary>
        IList<ActivityInstanceEntity> ListMultipleInstanceChildren(
            SQLBuilder kit,
            string mainActivityInstanceId,
            string processInstanceId,
            short? activityState);

        /// <summary>按主活动实例与流程实例列出有效多实例子节点（就绪、运行、办结、挂起）。</summary>
        IList<ActivityInstanceEntity> ListValidMultipleInstanceChildren(
            SQLBuilder kit,
            string mainActivityInstanceId,
            string processInstanceId);

        /// <summary>插入活动实例，返回主键。</summary>
        string Insert(SQLBuilder kit, ActivityInstanceEntity entity);

        /// <summary>
        /// 按主键更新。约定：只设主键与需要变更的列，其余保持 null；
        /// 复合 where / CAS 用 <see cref="EndState"/> / <see cref="CancelOpen"/> 等专用 API。
        /// </summary>
        void Update(SQLBuilder kit, ActivityInstanceEntity entity);

        /// <summary>按主键删除活动实例。</summary>
        void DeleteById(SQLBuilder kit, string activityInstanceId);

        /// <summary>按流程实例删除全部活动实例。</summary>
        void DeleteByProcessInstance(SQLBuilder kit, string processInstanceId);

        /// <summary>
        /// 仅更新 ActivityState + Updated*（如 Running/Suspended）。
        /// <paramref name="expectedCurrentState"/> 有值时 CAS：仅当前态匹配才更新。
        /// </summary>
        int UpdateState(
            SQLBuilder kit,
            string activityInstanceId,
            short newState,
            string updatedUserId = null,
            string updatedUserName = null,
            short? expectedCurrentState = null);

        /// <summary>
        /// 办结：ActivityState + Ended*。
        /// CAS：仅当当前态 ∈ Ready/Running/Suspended/Activated；影响行 0 表示非打开态或已办结。
        /// </summary>
        int EndState(
            SQLBuilder kit,
            string activityInstanceId,
            short newState,
            DateTime endedDateTime,
            string endedUserId = null,
            string endedUserName = null);

        /// <summary>
        /// 条件取消单节点：仅当当前态 ∈ Ready/Running/Suspended。
        /// </summary>
        int CancelOpen(
            SQLBuilder kit,
            string activityInstanceId,
            string updatedUserId = null,
            string updatedUserName = null);

        /// <summary>
        /// 按主节点批量改子节点状态（where MainActInstanceId + whereIn fromStates）。
        /// </summary>
        int UpdateChildrenState(
            SQLBuilder kit,
            string mainActivityInstanceId,
            short newState,
            IReadOnlyList<short> fromStates,
            string updatedUserId = null,
            string updatedUserName = null);

        /// <summary>CAS TokensHad：where 旧值 → 新值；成功返回 &gt;0。</summary>
        int CasIncreaseTokensHad(
            SQLBuilder kit,
            string activityInstanceId,
            int? previousTokensHad,
            int nextTokensHad);

        /// <summary>网关区间内打开态活动置 CanNotRenewInstance=1。</summary>
        int SetBlockedCanNotRenew(
            SQLBuilder kit,
            string processInstanceId,
            IReadOnlyList<string> activityIds);

        /// <summary>Terminate：打开态活动批量 Terminated + Ended*。</summary>
        int TerminateOpenByProcessInstance(
            SQLBuilder kit,
            string processInstanceId,
            DateTime endedDateTime,
            string endedUserId = null,
            string endedUserName = null);

        /// <summary>解析活动所属 ProcessId（供 Transition 分表路由）。</summary>
        string GetProcessId(SQLBuilder kit, string activityInstanceId);

        /// <summary>
        /// 条件完成活动级作业定时器：仅当 <c>JobTimerStatus=Ready</c> 时写 Completed + JobDoneAt。
        /// </summary>
        int CompleteJobTimerIfReady(SQLBuilder kit, string activityInstanceId, DateTime jobDoneAtUtc);
    }
}
