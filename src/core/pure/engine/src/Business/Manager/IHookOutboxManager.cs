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
/// Hook / Notifier Outbox 业务门面：Pending 入队、租约领取、Attempt/退避/死信等状态机。
/// Async Hook 与待办/抄送旁路默认先写 Outbox 再由 Worker 回调同一业务方法；列级 CAS 在 Storage。
/// 契约位于 pure；默认实现在 sailflow.runtime；库访问经 <see cref="sailflow.storage.IHookOutboxStorage"/>。
/// </summary>
public interface IHookOutboxManager
{
    /// <summary>写入待投递行，尝试次数为零（共用事务 kit）。</summary>
    void InsertPending(SQLBuilder kit, HookOutboxEntity entity);

    /// <summary>取已到期待投递行；未指定种类时不含办理人自动通过（共用事务 kit）。</summary>
    IList<HookOutboxEntity> GetPending(SQLBuilder kit, int limit = 50);

    /// <summary>按种类取已到期待投递行；种类为空时不含办理人自动通过（共用事务 kit）。</summary>
    IList<HookOutboxEntity> GetPending(SQLBuilder kit, int limit, string kind);

    /// <summary>认领已到期且未死信的待投递行，并置为处理中（共用事务 kit）。</summary>
    IList<HookOutboxEntity> TryClaimPending( SQLBuilder kit, int limit, int maxAttempts = HookOutboxOptions.DefaultMaxAttempts, int leaseSeconds = HookOutboxOptions.DefaultLeaseSeconds);

    /// <summary>按种类认领已到期且未死信的待投递行（共用事务 kit）。</summary>
    IList<HookOutboxEntity> TryClaimPending( SQLBuilder kit, int limit, int maxAttempts, int leaseSeconds, string kind);

    /// <summary>回收租约过期或陈旧的处理中行，改回待投递（共用事务 kit）。</summary>
    int ReclaimStaleProcessing(SQLBuilder kit, DateTime staleBeforeUtc, DateTime? nowUtc = null);

    /// <summary>把指定处理中行改回待投递并清租约（须匹配当前租约 CAS；共用事务 kit）。</summary>
    void ResetProcessing(SQLBuilder kit, string id);

    /// <summary>标为成功并清租约（共用事务 kit）；CAS 未命中返回 false。</summary>
    bool MarkSucceeded(SQLBuilder kit, HookOutboxEntity row);

    /// <summary>策略性跳过为终态，不进入失败重试（共用事务 kit）。</summary>
    void MarkSkipped(SQLBuilder kit, HookOutboxEntity row, string note = null);

    /// <summary>节点令牌落库后，给尚未绑定的办理人自动通过记录写上该令牌主键（共用事务 kit）。</summary>
    int BindAssigneeAutoApproveActivityInstance( SQLBuilder kit, string processInstanceId, string activityId, string activityInstanceId);

    /// <summary>回到待投递并推迟下次重试，不增加尝试次数（共用事务 kit）。</summary>
    void Postpone(SQLBuilder kit, HookOutboxEntity row, TimeSpan delay, string note = null);

    /// <summary>记录失败：未达上限则退避后回到待投递，否则标为死信（共用事务 kit）。</summary>
    void MarkFailed(SQLBuilder kit, HookOutboxEntity row, string error, int maxAttempts = HookOutboxOptions.DefaultMaxAttempts);

    /// <summary>把死信行重置为待投递并清尝试次数（共用事务 kit）。</summary>
    void ResetDead(SQLBuilder kit, string id);

    /// <summary>按状态查询发件箱行（共用事务 kit）。</summary>
    IList<HookOutboxEntity> QueryByStatus(SQLBuilder kit, string status, int limit = 100);

    /// <summary>查询死信行（共用事务 kit）。</summary>
    IList<HookOutboxEntity> QueryDead(SQLBuilder kit, int limit = 100);

    /// <summary>按流程编码与处理器过滤死信行（共用事务 kit）。</summary>
    IList<HookOutboxEntity> QueryDead( SQLBuilder kit, int limit, string processCode, string handlerName);

    /// <summary>按状态计数（共用事务 kit）。</summary>
    int CountByStatus(SQLBuilder kit, string status);

    /// <summary>批量把死信重置为待投递，返回成功条数（共用事务 kit）。</summary>
    int ResetDeadBatch(SQLBuilder kit, IEnumerable<string> ids);

    /// <summary>按条数上限把死信重置为待投递（共用事务 kit）。</summary>
    int ResetAllDead(SQLBuilder kit, int limit = 500);

    /// <summary>按保留天数删除已成功、已跳过和死信的过期行（共用事务 kit）。</summary>
    int PurgeExpiredTerminal( SQLBuilder kit, int succeededRetentionDays, int deadRetentionDays, int batchSize = HookOutboxOptions.DefaultPurgeBatchSize, DateTime? nowUtc = null);
}
