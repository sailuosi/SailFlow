using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>
    /// 流程实例表纯库交互（kit 首参、无状态）。
    /// 热点：状态列更新走 <see cref="UpdateState"/>，勿热路径整行 Update。
    /// </summary>
    public interface IProcessInstanceStorage
    {
        /// <summary>按主键读取流程实例。</summary>
        ProcessInstanceEntity GetById(SQLBuilder kit, string processInstanceId);

        /// <summary>按主键异步读取流程实例。</summary>
        Task<ProcessInstanceEntity> GetByIdAsync(
            SQLBuilder kit,
            string processInstanceId,
            CancellationToken cancellationToken = default);

        /// <summary>插入流程实例，返回主键。</summary>
        string Insert(SQLBuilder kit, ProcessInstanceEntity entity);

        /// <summary>整行更新。热点状态走 <see cref="UpdateState"/>，勿热路径整行 Update。</summary>
        void Update(SQLBuilder kit, ProcessInstanceEntity entity);

        /// <summary>按主键删除流程实例。</summary>
        void DeleteById(SQLBuilder kit, string processInstanceId);

        /// <summary>
        /// 仅更新状态及相关审计列；返回影响行数。
        /// <paramref name="endedDateTime"/> 非 null 时同步写 Ended*（Complete 场景）。
        /// <paramref name="expectedCurrentState"/> 非 null 时 WHERE 须匹配旧状态（乐观条件更新）。
        /// </summary>
        int UpdateState(
            SQLBuilder kit,
            string processInstanceId,
            short newState,
            string updatedUserId = null,
            string updatedUserName = null,
            DateTime? endedDateTime = null,
            string endedUserId = null,
            string endedUserName = null,
            short? expectedCurrentState = null);

        /// <summary>按 BizPK+ProcessId+Version 批量 Discard（含 RecordStatusInvalid）。</summary>
        int DiscardByVersion(
            SQLBuilder kit,
            string bizPK,
            string processId,
            string version,
            string updatedUserId,
            string updatedUserName);

        /// <summary>召回子流程：按 InvokedActInstanceId + Suspended 查最新一条。</summary>
        IList<ProcessInstanceEntity> ListSuspendedByInvokedActivity(
            SQLBuilder kit,
            string invokedActivityInstanceId);

        /// <summary>按流程设计键与版本取创建时间最新的一条。</summary>
        ProcessInstanceEntity GetByVersion(SQLBuilder kit, string processId, string version);

        /// <summary>按业务主键、流程与版本取未作废的最新实例。</summary>
        ProcessInstanceEntity GetCurrentValid(
            SQLBuilder kit,
            string bizPK,
            string processId,
            string version);

        /// <summary>按业务主键列出未作废实例，创建时间降序。</summary>
        IList<ProcessInstanceEntity> ListValidByBiz(SQLBuilder kit, string bizPK);

        /// <summary>按业务主键、流程与版本列出未作废实例，创建时间降序。</summary>
        IList<ProcessInstanceEntity> ListValidByBizProcessVersion(
            SQLBuilder kit,
            string bizPK,
            string processId,
            string version);

        /// <summary>按业务主键、主流程与子流程列出未作废实例，创建时间降序。</summary>
        IList<ProcessInstanceEntity> ListValidSubProcess(
            SQLBuilder kit,
            string bizPK,
            string processId,
            string subProcessId);

        /// <summary>按业务主键与流程列出未作废且就绪或运行中的实例，创建时间降序。</summary>
        IList<ProcessInstanceEntity> ListValidReadyOrRunning(
            SQLBuilder kit,
            string bizPK,
            string processId);

        /// <summary>按唤起活动实例与活动列出未作废的已办结子流程，创建时间降序。</summary>
        IList<ProcessInstanceEntity> ListCompletedByInvoked(
            SQLBuilder kit,
            string invokedActivityInstanceId,
            string invokedActivityId);

        /// <summary>
        /// 条件完成实例级作业定时器：仅当 <c>JobTimerStatus=Ready</c> 时写 Completed + JobDoneAt。
        /// </summary>
        int CompleteJobTimerIfReady(SQLBuilder kit, string processInstanceId, DateTime jobDoneAtUtc);
    }
}
