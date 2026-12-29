using System;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.storage;

namespace sailflow.data.Storage;

/// <summary>默认 <see cref="ISignalConsumeStorage"/>。</summary>
public class DefaultSignalConsumeStorage : ISignalConsumeStorage
{
    public virtual SignalConsumeEntity GetByDeliveryJob(SQLBuilder kit, string deliveryId, string jobInfoId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(deliveryId) || string.IsNullOrWhiteSpace(jobInfoId))
            return null;

        var clip = kit.useClip();
        clip.from<SignalConsumeEntity>(out var s)
            .where(() => s.DeliveryId, deliveryId.Trim())
            .where(() => s.JobInfoId, jobInfoId.Trim());
        return clip.select(s).queryList()?.FirstOrDefault();
    }

    public virtual bool TryInsertClaimed(SQLBuilder kit, SignalConsumeEntity entity)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (entity == null)
            throw new ArgumentNullException(nameof(entity));

        try
        {
            var newId = kit.useRepo<SignalConsumeEntity, string>().InsertReturnId(entity);
            entity.SignalConsumeId = newId;
            return true;
        }
        catch
        {
            return GetByDeliveryJob(kit, entity.DeliveryId, entity.JobInfoId) == null
                ? throw new InvalidOperationException("signal consume insert failed")
                : false;
        }
    }

    public virtual int CasReclaimExpired(SQLBuilder kit, string id, DateTime now, DateTime leasedUntil)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(id))
            return 0;

        var clip = kit.useClip();
        clip.setTable<SignalConsumeEntity>(out var s)
            .set(() => s.LeasedUntil, leasedUntil)
            .set(() => s.UpdatedDateTime, now)
            .where(() => s.SignalConsumeId, id.Trim())
            .where(() => s.Status, SignalConsumeStatus.Claimed)
            .where(() => s.LeasedUntil, now, "<");
        return clip.doUpdate();
    }

    public virtual int CasMarkSucceeded(SQLBuilder kit, string id, string processInstanceId, DateTime now)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(id))
            return 0;

        var clip = kit.useClip();
        clip.setTable<SignalConsumeEntity>(out var s)
            .set(() => s.Status, SignalConsumeStatus.Succeeded)
            .set(() => s.ProcessInstanceId, processInstanceId)
            .setToNull(() => s.LeasedUntil)
            .set(() => s.UpdatedDateTime, now)
            .where(() => s.SignalConsumeId, id.Trim())
            .where(() => s.Status, SignalConsumeStatus.Claimed);
        return clip.doUpdate();
    }

    public virtual int DeleteClaimed(SQLBuilder kit, string id)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(id))
            return 0;

        var clip = kit.useClip();
        clip.setTable<SignalConsumeEntity>(out var s)
            .where(() => s.SignalConsumeId, id.Trim())
            .where(() => s.Status, SignalConsumeStatus.Claimed);
        return clip.doDelete();
    }
}
