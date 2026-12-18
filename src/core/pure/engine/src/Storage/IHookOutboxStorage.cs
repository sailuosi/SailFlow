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

        /// <summary>
        /// 按主键更新。约定：只设主键与变更列，其余 null（IgnoreNull）；
        /// 复合 where / CAS 走 Cas* 专用 API。
        /// </summary>
        void Update(SQLBuilder kit, HookOutboxEntity entity);

        /// <summary>CAS Dead→Pending：清 Attempt/NextRetryAt/LastError；返回影响行数。</summary>
        int CasResetDead(SQLBuilder kit, string id, DateTime updatedAtUtc);

        /// <summary>CAS Pending→Processing，并写 UpdatedAt/LeasedUntil；返回影响行数。</summary>
        int CasClaimPending(
            SQLBuilder kit,
            string id,
            DateTime updatedAtUtc,
            DateTime leasedUntilUtc);

        /// <summary>
        /// CAS Processing→Pending，清空 LeasedUntil；仅回收租约已过期或陈旧 Processing 行。
        /// </summary>
        int CasResetProcessingToPending(
            SQLBuilder kit,
            string id,
            DateTime updatedAtUtc,
            DateTime nowUtc,
            DateTime staleBeforeUtc);

        /// <summary>
        /// CAS Processing→Pending（须匹配租约，与 MarkFailed/Succeeded 同谓词）；返回影响行数。
        /// </summary>
        int CasResetProcessingByLease(
            SQLBuilder kit,
            string id,
            DateTime updatedAtUtc,
            DateTime? expectedLeasedUntilUtc);

        /// <summary>CAS Processing→Succeeded（须匹配租约）；返回影响行数。</summary>
        int CasMarkSucceeded(
            SQLBuilder kit,
            string id,
            DateTime updatedAtUtc,
            DateTime? expectedLeasedUntilUtc);

        /// <summary>CAS Processing→Skipped（须匹配租约）；返回影响行数。</summary>
        int CasMarkSkipped(
            SQLBuilder kit,
            string id,
            DateTime updatedAtUtc,
            DateTime? expectedLeasedUntilUtc,
            string lastError);

        /// <summary>CAS Processing→Pending 并推迟（须匹配租约）；返回影响行数。</summary>
        int CasPostpone(
            SQLBuilder kit,
            string id,
            DateTime updatedAtUtc,
            DateTime? expectedLeasedUntilUtc,
            DateTime nextRetryAtUtc,
            string lastError);

        /// <summary>CAS Processing→Pending/Dead（须匹配租约）；返回影响行数。</summary>
        int CasMarkFailed(
            SQLBuilder kit,
            string id,
            DateTime updatedAtUtc,
            DateTime? expectedLeasedUntilUtc,
            int attempt,
            string lastError,
            string status,
            DateTime? nextRetryAtUtc);

        /// <summary>按主键删除。</summary>
        void DeleteById(SQLBuilder kit, string id);

        /// <summary>仅当当前状态仍为 expectedStatus 时删除；返回影响行数。</summary>
        int DeleteIfStatus(SQLBuilder kit, string id, string expectedStatus);

        /// <summary>锚点回写：仅当 ActivityInstanceId 仍为空时写入。</summary>
        int BindActivityInstanceIfUnbound(
            SQLBuilder kit,
            string hookOutboxId,
            string activityInstanceId,
            DateTime updatedAtUtc);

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
