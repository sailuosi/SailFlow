using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>
    /// 待办任务表 / 任务视图纯库交互（kit 首参、无状态）。
    /// 更新约定：按主键改单实体时用 <see cref="Update"/>（未改列传 null，依赖 IgnoreNull）；
    /// 非主键或多条件复合 where（如办结 CAS）走 <see cref="UpdateState"/> / <see cref="EndState"/> 等专用 API。
    /// </summary>
    public interface ITaskStorage
    {
        /// <summary>按主键读取任务行。</summary>
        TaskEntity GetById(SQLBuilder kit, string taskId);

        /// <summary>按主键读取任务视图。</summary>
        TaskViewEntity GetViewById(SQLBuilder kit, string taskId);

        /// <summary>按主键异步读取任务视图。</summary>
        Task<TaskViewEntity> GetViewByIdAsync(
            SQLBuilder kit,
            string taskId,
            CancellationToken cancellationToken = default);

        /// <summary>插入任务，返回主键。</summary>
        string Insert(SQLBuilder kit, TaskEntity entity);

        /// <summary>
        /// 按主键更新。约定：只设主键与需要变更的列，其余保持 null（IgnoreNull 不写 SET）；
        /// 勿把已 Get 的满实体无差别整行回写当习惯。复合 where / CAS 用 <see cref="EndState"/> 等专用 API。
        /// </summary>
        void Update(SQLBuilder kit, TaskEntity entity);

        /// <summary>按主键删除任务。</summary>
        void DeleteById(SQLBuilder kit, string taskId);

        /// <summary>按流程实例删除全部任务。</summary>
        void DeleteByProcessInstance(SQLBuilder kit, string processInstanceId);

        /// <summary>按流程实例列出全部任务（归档闭包等）。</summary>
        IList<TaskEntity> ListByProcessInstance(SQLBuilder kit, string processInstanceId);

        /// <summary>仅更新 TaskState + Updated*（如 Reading）。无期望态，新调用请用带 expectedCurrentState 的重载。</summary>
        int UpdateState(
            SQLBuilder kit,
            string taskId,
            short newState,
            string updatedUserId = null,
            string updatedUserName = null);

        /// <summary>仅更新 TaskState + Updated*；<paramref name="expectedCurrentState"/> 有值时 CAS。</summary>
        int UpdateState(
            SQLBuilder kit,
            string taskId,
            short newState,
            string updatedUserId,
            string updatedUserName,
            short? expectedCurrentState);

        /// <summary>
        /// 打开已阅 CAS：仅 Waiting|Reading → Reading；影响行数 0 表示闭态或并发未命中。
        /// </summary>
        int BeginReading(
            SQLBuilder kit,
            string taskId,
            string updatedUserId = null,
            string updatedUserName = null);

        /// <summary>
        /// 仅将 <c>Closed</c> 且 EndType 为指定 parked 类型的任务重开为 Waiting。
        /// 清空办结字段、DueAt 与 ReadAt，IsRead 置 0，并刷新 SendAt/ActiveAt；GotAt 保留。影响行数 0 表示 CAS 未命中。
        /// </summary>
        int ReopenParkedState(
            SQLBuilder kit,
            string taskId,
            string expectedEndType,
            DateTime sendAt,
            DateTime activeAt,
            string updatedUserId = null,
            string updatedUserName = null);

        /// <summary>办结：TaskState + CompletedAt + Ended* + 可选 EndType/Msg。</summary>
        int EndState(
            SQLBuilder kit,
            string taskId,
            short newState,
            DateTime completedAt,
            string endedUserId = null,
            string endedUserName = null,
            string endType = null,
            string msg = null);

        /// <summary>列出进程下 Waiting/Reading 待办（Terminate 发事件前快照）。</summary>
        IList<TaskEntity> ListOpenByProcessInstance(SQLBuilder kit, string processInstanceId);

        /// <summary>批量取消进程下 Waiting/Reading 待办。</summary>
        int CancelOpenByProcessInstance(
            SQLBuilder kit,
            string processInstanceId,
            DateTime completedAt,
            string endedUserId = null,
            string endedUserName = null);

        /// <summary>按流程实例与活动实例列出任务。</summary>
        IList<TaskEntity> ListByActivity(
            SQLBuilder kit,
            string processInstanceId,
            string activityInstanceId);

        /// <summary>按流程实例与多个活动实例列出任务。</summary>
        IList<TaskEntity> ListByActivityIds(
            SQLBuilder kit,
            string processInstanceId,
            IReadOnlyList<string> activityInstanceIds);

        /// <summary>按流程实例与活动实例列出任务视图。</summary>
        IList<TaskViewEntity> ListViewsByActivity(
            SQLBuilder kit,
            string processInstanceId,
            string activityInstanceId);

        /// <summary>同 <see cref="ListViewsByActivity"/>，异步。</summary>
        Task<IList<TaskViewEntity>> ListViewsByActivityAsync(
            SQLBuilder kit,
            string processInstanceId,
            string activityInstanceId,
            CancellationToken cancellationToken = default);

        /// <summary>本人在活动实例上的办理任务视图（ProcessState=2, ActivityType∈4/5/6, ActivityState∈1/2）。</summary>
        IList<TaskViewEntity> ListMineViewsByActivityInstance(
            SQLBuilder kit,
            string activityInstanceId,
            string userId);

        /// <summary>同 <see cref="ListMineViewsByActivityInstance"/>，异步。</summary>
        Task<IList<TaskViewEntity>> ListMineViewsByActivityInstanceAsync(
            SQLBuilder kit,
            string activityInstanceId,
            string userId,
            CancellationToken cancellationToken = default);

        /// <summary>本人在 Biz+Process 上的办理任务视图（含 WorkItemType=1 OR）。</summary>
        IList<TaskViewEntity> ListMineViewsByBizProcess(
            SQLBuilder kit,
            string bizPK,
            string processId,
            string userId);

        /// <summary>按沟通源 Task 取 Waiting/Reading 行（Participant 过滤留 Manager）。</summary>
        IList<TaskEntity> ListOpenByConsultSrc(SQLBuilder kit, string consultSrcTaskId);
    }
}
