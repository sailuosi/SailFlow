using System;
using System.Collections.Generic;
using mooSQL.data;
using sailflow.data;

namespace sailflow.storage
{
    /// <summary>
    /// Hook Outbox 表纯库交互（kit 首参、无状态）。
    /// 状态机策略（Attempt/退避/跳过原因）留 Manager；本层只做列写与 CAS。
    /// </summary>
    public interface IHookOutboxStorage
    {
        /// <summary>插入 Outbox 行。</summary>
        void Insert(SQLBuilder kit, HookOutboxEntity entity);

        /// <summary>按主键读取 Outbox 行。</summary>
        HookOutboxEntity GetById(SQLBuilder kit, string id);

        /// <summary>整行 Update（Manager 已填好 Status/Attempt/Lease 等列）。</summary>
        void Update(SQLBuilder kit, HookOutboxEntity entity);

        /// <summary>CAS Pending→Processing，并写 UpdatedAt/LeasedUntil；返回影响行数。</summary>
        int CasClaimPending(
            SQLBuilder kit,
            string id,
            DateTime updatedAtUtc,
            DateTime leasedUntilUtc);

        /// <summary>CAS Processing→Pending，清空 LeasedUntil；返回影响行数。</summary>
        int CasResetProcessingToPending(SQLBuilder kit, string id, DateTime updatedAtUtc);

        /// <summary>CAS Processing→Succeeded；返回影响行数（0 表示租约已丢/已被他人结案）。</summary>
        int CasMarkSucceeded(SQLBuilder kit, string id, DateTime updatedAtUtc);

        /// <summary>按主键删除。</summary>
        void DeleteById(SQLBuilder kit, string id);

        /// <summary>
        /// Pending 且到期；<paramref name="kind"/> 非空按 Kind 过滤，
        /// 为空则排除 AssigneeAutoApprove。
        /// </summary>
        IList<HookOutboxEntity> ListPendingDue(
            SQLBuilder kit,
            int limit,
            DateTime nowUtc,
            string kind = null);

        /// <summary>按状态列出，创建时间升序，最多 <paramref name="limit"/> 条。</summary>
        IList<HookOutboxEntity> ListByStatus(SQLBuilder kit, string status, int limit);

        /// <summary>列出 Dead 行；流程编码、处理器名非空时再过滤。</summary>
        IList<HookOutboxEntity> ListDead(
            SQLBuilder kit,
            int limit,
            string processCode = null,
            string handlerName = null);

        /// <summary>按状态计数。</summary>
        int CountByStatus(SQLBuilder kit, string status);

        /// <summary>列出租约已过期，或无租约且更新时间早于阈值的 Processing 行。</summary>
        IList<HookOutboxEntity> ListStaleProcessing(
            SQLBuilder kit,
            DateTime nowUtc,
            DateTime staleBeforeUtc,
            int limit);

        /// <summary>列出指定状态且更新（无更新时间则看创建）早于截止时间的行。</summary>
        IList<HookOutboxEntity> ListTerminalOlderThan(
            SQLBuilder kit,
            string status,
            DateTime olderThanUtc,
            int limit);

        /// <summary>待绑定 ActivityInstanceId 的 AssigneeAutoApprove Pending 行。</summary>
        IList<HookOutboxEntity> ListUnboundAssigneeAutoApprove(
            SQLBuilder kit,
            string processInstanceId,
            int limit);
    }
}
