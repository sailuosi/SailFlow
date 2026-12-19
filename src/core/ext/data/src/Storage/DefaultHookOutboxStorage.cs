using System;
using System.Collections.Generic;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.hooks;
using sailflow.storage;

namespace sailflow.data.Storage;

/// <summary>默认 <see cref="IHookOutboxStorage"/>。</summary>
public class DefaultHookOutboxStorage : IHookOutboxStorage
{
    public virtual void Insert(SQLBuilder kit, HookOutboxEntity entity)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (entity == null)
            throw new ArgumentNullException(nameof(entity));
        kit.useRepo<HookOutboxEntity>().Insert(entity);
    }

    public virtual HookOutboxEntity GetById(SQLBuilder kit, string id)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(id))
            return null;
        return kit.useRepo<HookOutboxEntity>().GetById(id.Trim());
    }

    public virtual void Update(SQLBuilder kit, HookOutboxEntity entity)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (entity == null)
            throw new ArgumentNullException(nameof(entity));
        kit.useRepo<HookOutboxEntity>().Update(entity);
    }

    public virtual int CasResetDead(SQLBuilder kit, string id, DateTime updatedAtUtc)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(id))
            return 0;

        var clip = kit.useClip();
        clip.setTable<HookOutboxEntity>(out var o)
            .set(() => o.Status, HookOutboxStatus.Pending)
            .set(() => o.Attempt, 0)
            .setToNull(() => o.NextRetryAt)
            .setToNull(() => o.LastError)
            .set(() => o.UpdatedAt, updatedAtUtc)
            .where(() => o.HookOutboxId, id.Trim())
            .where(() => o.Status, HookOutboxStatus.Dead);
        return clip.doUpdate();
    }

    public virtual int CasClaimPending(
        SQLBuilder kit,
        string id,
        DateTime updatedAtUtc,
        DateTime leasedUntilUtc)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(id))
            return 0;

        var clip = kit.useClip();
        clip.setTable<HookOutboxEntity>(out var o)
            .set(() => o.Status, HookOutboxStatus.Processing)
            .set(() => o.UpdatedAt, updatedAtUtc)
            .set(() => o.LeasedUntil, leasedUntilUtc)
            .where(() => o.HookOutboxId, id.Trim())
            .where(() => o.Status, HookOutboxStatus.Pending);
        return clip.doUpdate();
    }

    public virtual int CasResetProcessingToPending(
        SQLBuilder kit,
        string id,
        DateTime updatedAtUtc,
        DateTime nowUtc,
        DateTime staleBeforeUtc)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(id))
            return 0;

        var clip = kit.useClip();
        clip.setTable<HookOutboxEntity>(out var u)
            .set(() => u.Status, HookOutboxStatus.Pending)
            .setToNull(() => u.LeasedUntil)
            .set(() => u.UpdatedAt, updatedAtUtc)
            .where(() => u.HookOutboxId, id.Trim())
            .where(() => u.Status, HookOutboxStatus.Processing)
            .where(() =>
                (u.LeasedUntil != null && u.LeasedUntil < nowUtc)
                || (u.LeasedUntil == null && u.UpdatedAt != null && u.UpdatedAt < staleBeforeUtc));
        return clip.doUpdate();
    }

    public virtual int CasResetProcessingByLease(
        SQLBuilder kit,
        string id,
        DateTime updatedAtUtc,
        DateTime? expectedLeasedUntilUtc)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(id))
            return 0;

        var clip = kit.useClip();
        clip.setTable<HookOutboxEntity>(out var o)
            .set(() => o.Status, HookOutboxStatus.Pending)
            .setToNull(() => o.LeasedUntil)
            .set(() => o.UpdatedAt, updatedAtUtc)
            .where(() => o.HookOutboxId, id.Trim())
            .where(() => o.Status, HookOutboxStatus.Processing);
        if (expectedLeasedUntilUtc == null)
            clip.where(() => o.LeasedUntil == null);
        else
            clip.where(() => o.LeasedUntil, expectedLeasedUntilUtc.Value);
        return clip.doUpdate();
    }

    public virtual int CasMarkSucceeded(
        SQLBuilder kit,
        string id,
        DateTime updatedAtUtc,
        DateTime? expectedLeasedUntilUtc)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(id))
            return 0;

        var clip = kit.useClip();
        clip.setTable<HookOutboxEntity>(out var o)
            .set(() => o.Status, HookOutboxStatus.Succeeded)
            .setToNull(() => o.LeasedUntil)
            .set(() => o.UpdatedAt, updatedAtUtc)
            .where(() => o.HookOutboxId, id.Trim())
            .where(() => o.Status, HookOutboxStatus.Processing);
        if (expectedLeasedUntilUtc == null)
            clip.where(() => o.LeasedUntil == null);
        else
            clip.where(() => o.LeasedUntil, expectedLeasedUntilUtc.Value);
        return clip.doUpdate();
    }

    public virtual int CasMarkSkipped(
        SQLBuilder kit,
        string id,
        DateTime updatedAtUtc,
        DateTime? expectedLeasedUntilUtc,
        string lastError)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(id))
            return 0;

        var clip = kit.useClip();
        clip.setTable<HookOutboxEntity>(out var o)
            .set(() => o.Status, HookOutboxStatus.Skipped)
            .setToNull(() => o.LeasedUntil)
            .setToNull(() => o.NextRetryAt)
            .set(() => o.UpdatedAt, updatedAtUtc);
        if (!string.IsNullOrEmpty(lastError))
            clip.set(() => o.LastError, Truncate(lastError, 2000));
        clip.where(() => o.HookOutboxId, id.Trim())
            .where(() => o.Status, HookOutboxStatus.Processing);
        if (expectedLeasedUntilUtc == null)
            clip.where(() => o.LeasedUntil == null);
        else
            clip.where(() => o.LeasedUntil, expectedLeasedUntilUtc.Value);
        return clip.doUpdate();
    }

    public virtual int CasPostpone(
        SQLBuilder kit,
        string id,
        DateTime updatedAtUtc,
        DateTime? expectedLeasedUntilUtc,
        DateTime nextRetryAtUtc,
        string lastError)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(id))
            return 0;

        var clip = kit.useClip();
        clip.setTable<HookOutboxEntity>(out var o)
            .set(() => o.Status, HookOutboxStatus.Pending)
            .setToNull(() => o.LeasedUntil)
            .set(() => o.NextRetryAt, nextRetryAtUtc)
            .set(() => o.UpdatedAt, updatedAtUtc);
        if (!string.IsNullOrEmpty(lastError))
            clip.set(() => o.LastError, Truncate(lastError, 2000));
        clip.where(() => o.HookOutboxId, id.Trim())
            .where(() => o.Status, HookOutboxStatus.Processing);
        if (expectedLeasedUntilUtc == null)
            clip.where(() => o.LeasedUntil == null);
        else
            clip.where(() => o.LeasedUntil, expectedLeasedUntilUtc.Value);
        return clip.doUpdate();
    }

    public virtual int CasMarkFailed(
        SQLBuilder kit,
        string id,
        DateTime updatedAtUtc,
        DateTime? expectedLeasedUntilUtc,
        int attempt,
        string lastError,
        string status,
        DateTime? nextRetryAtUtc)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(id))
            return 0;

        var clip = kit.useClip();
        clip.setTable<HookOutboxEntity>(out var o)
            .set(() => o.Status, status)
            .setToNull(() => o.LeasedUntil)
            .set(() => o.Attempt, attempt)
            .set(() => o.UpdatedAt, updatedAtUtc)
            .set(() => o.LastError, Truncate(lastError, 2000));
        if (nextRetryAtUtc != null)
            clip.set(() => o.NextRetryAt, nextRetryAtUtc);
        else
            clip.setToNull(() => o.NextRetryAt);
        clip.where(() => o.HookOutboxId, id.Trim())
            .where(() => o.Status, HookOutboxStatus.Processing);
        if (expectedLeasedUntilUtc == null)
            clip.where(() => o.LeasedUntil == null);
        else
            clip.where(() => o.LeasedUntil, expectedLeasedUntilUtc.Value);
        return clip.doUpdate();
    }

    static string Truncate(string value, int max)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= max)
            return value;
        return value.Substring(0, max);
    }

    public virtual void DeleteById(SQLBuilder kit, string id)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(id))
            return;
        kit.useRepo<HookOutboxEntity, string>().DeleteById(id.Trim());
    }

    public virtual int DeleteIfStatus(SQLBuilder kit, string id, string expectedStatus)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(expectedStatus))
            return 0;
        var clip = kit.useClip();
        clip.setTable<HookOutboxEntity>(out var o)
            .where(() => o.HookOutboxId, id.Trim())
            .where(() => o.Status, expectedStatus);
        return clip.doDelete();
    }

    public virtual int BindActivityInstanceIfUnbound(
        SQLBuilder kit,
        string hookOutboxId,
        string activityInstanceId,
        DateTime updatedAtUtc)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(hookOutboxId) || string.IsNullOrWhiteSpace(activityInstanceId))
            return 0;
        var clip = kit.useClip();
        clip.setTable<HookOutboxEntity>(out var o)
            .set(() => o.ActivityInstanceId, activityInstanceId.Trim())
            .set(() => o.UpdatedAt, updatedAtUtc)
            .where(() => o.HookOutboxId, hookOutboxId.Trim())
            .whereIsNull(() => o.ActivityInstanceId);
        return clip.doUpdate();
    }

    public virtual IList<HookOutboxEntity> ListPendingDue(
        SQLBuilder kit,
        int limit,
        DateTime nowUtc,
        string kind = null)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var take = Math.Max(1, limit);
        var clip = kit.useClip();
        clip.from<HookOutboxEntity>(out var o)
            .where(() => o.Status, HookOutboxStatus.Pending);
        if (!string.IsNullOrEmpty(kind))
            clip.where(() => o.Kind, kind);
        else
            clip.where(() => o.Kind != HookOutboxKinds.AssigneeAutoApprove);
        clip.orderBy(() => o.CreatedAt);
        // SQLite 上 `NextRetryAt == null` 的 clip 可能匹配不到，改内存过滤到期行
        var pending = clip.select(o).take(Math.Max(take * 3, take)).queryList()?.ToList()
                      ?? new List<HookOutboxEntity>();
        return pending
            .Where(r => r.NextRetryAt == null || r.NextRetryAt <= nowUtc)
            .Take(take)
            .ToList();
    }

    public virtual IList<HookOutboxEntity> ListByStatus(SQLBuilder kit, string status, int limit)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var take = Math.Max(1, limit);
        var clip = kit.useClip();
        clip.from<HookOutboxEntity>(out var o)
            .where(() => o.Status, status)
            .orderBy(() => o.CreatedAt);
        return clip.select(o).take(take).queryList()?.ToList()
               ?? new List<HookOutboxEntity>();
    }

    public virtual IList<HookOutboxEntity> ListDead(
        SQLBuilder kit,
        int limit,
        string processCode = null,
        string handlerName = null)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var take = Math.Max(1, limit);
        var clip = kit.useClip();
        clip.from<HookOutboxEntity>(out var o)
            .where(() => o.Status, HookOutboxStatus.Dead);
        if (!string.IsNullOrEmpty(processCode))
            clip.where(() => o.ProcessCode, processCode);
        if (!string.IsNullOrEmpty(handlerName))
            clip.where(() => o.HandlerName, handlerName);
        clip.orderBy(() => o.CreatedAt);
        return clip.select(o).take(take).queryList()?.ToList()
               ?? new List<HookOutboxEntity>();
    }

    public virtual int CountByStatus(SQLBuilder kit, string status)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clip = kit.useClip();
        clip.from<HookOutboxEntity>(out var o)
            .where(() => o.Status, status);
        return clip.select(o).count();
    }

    public virtual IList<HookOutboxEntity> ListStaleProcessing(
        SQLBuilder kit,
        DateTime nowUtc,
        DateTime staleBeforeUtc,
        int limit)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var take = Math.Max(1, limit);
        var clip = kit.useClip();
        clip.from<HookOutboxEntity>(out var o)
            .where(() => o.Status, HookOutboxStatus.Processing)
            .where(() =>
                (o.LeasedUntil != null && o.LeasedUntil < nowUtc)
                || (o.LeasedUntil == null && o.UpdatedAt != null && o.UpdatedAt < staleBeforeUtc))
            .orderBy(() => o.CreatedAt);
        return clip.select(o).take(take).queryList()?.ToList()
               ?? new List<HookOutboxEntity>();
    }

    public virtual IList<HookOutboxEntity> ListTerminalOlderThan(
        SQLBuilder kit,
        string status,
        DateTime olderThanUtc,
        int limit)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (limit <= 0)
            return new List<HookOutboxEntity>();

        var clip = kit.useClip();
        clip.from<HookOutboxEntity>(out var o)
            .where(() => o.Status, status)
            .where(() =>
                (o.UpdatedAt != null && o.UpdatedAt < olderThanUtc)
                || (o.UpdatedAt == null && o.CreatedAt != null && o.CreatedAt < olderThanUtc))
            .orderBy(() => o.CreatedAt);
        return clip.select(o).take(limit).queryList()?.ToList()
               ?? new List<HookOutboxEntity>();
    }

    public virtual IList<HookOutboxEntity> ListUnboundAssigneeAutoApprove(
        SQLBuilder kit,
        string processInstanceId,
        int limit)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return new List<HookOutboxEntity>();

        var take = Math.Max(1, limit);
        var clip = kit.useClip();
        clip.from<HookOutboxEntity>(out var o)
            .where(() => o.Kind, HookOutboxKinds.AssigneeAutoApprove)
            .where(() => o.ProcessInstanceId, processInstanceId.Trim())
            .where(() => o.Status, HookOutboxStatus.Pending)
            .where(() => o.ActivityInstanceId == null)
            .orderBy(() => o.CreatedAt);
        return clip.select(o).take(take).queryList()?.ToList()
               ?? new List<HookOutboxEntity>();
    }
}
