using System;
using System.Collections.Generic;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.storage;

namespace sailflow.data.Storage;

/// <summary>默认 <see cref="IFissionCohortStorage"/>。</summary>
public class DefaultFissionCohortStorage : IFissionCohortStorage
{
    public virtual void LockBatch(SQLBuilder kit, string processInstanceId, DateTime now)
    {
        var clip = kit.useClip();
        clip.setTable<FissionCohortEntity>(out var row)
            .set(() => row.UpdatedDateTime, now)
            .where(() => row.ProcessInstanceId, processInstanceId)
            .whereIsNull(() => row.ParentId);
        clip.doUpdate();
    }

    public virtual FissionCohortEntity GetById(SQLBuilder kit, string cohortId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(cohortId))
            return null!;
        return kit.findRowById<FissionCohortEntity>(cohortId.Trim());
    }

    public virtual string Insert(SQLBuilder kit, FissionCohortEntity entity)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (entity == null)
            throw new ArgumentNullException(nameof(entity));
        var newId = kit.insertReturnId<FissionCohortEntity, string>(entity);
        entity.FissionCohortId = newId;
        return newId;
    }

    public virtual void Update(SQLBuilder kit, FissionCohortEntity entity)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (entity == null)
            throw new ArgumentNullException(nameof(entity));
        kit.update(entity);
        var joinHold = entity.JoinHold ?? (byte)0;
        var clip = kit.useClip();
        clip.setTable<FissionCohortEntity>(out var row)
            .set(() => row.JoinHold, joinHold)
            .where(() => row.FissionCohortId, entity.FissionCohortId);
        clip.doUpdate();
    }

    public virtual IList<FissionCohortEntity> ListByProcessInstance(SQLBuilder kit, string processInstanceId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return new List<FissionCohortEntity>();
        var clip = kit.useClip();
        clip.from<FissionCohortEntity>(out var row)
            .where(() => row.ProcessInstanceId, processInstanceId.Trim());
        return clip.select(row).queryList()?.ToList() ?? new List<FissionCohortEntity>();
    }

    public virtual FissionCohortEntity GetByActivityInstance(SQLBuilder kit, string activityInstanceId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(activityInstanceId))
            return null!;
        var clip = kit.useClip();
        clip.from<FissionCohortEntity>(out var row)
            .where(() => row.ActivityInstanceId, activityInstanceId.Trim());
        return clip.select(row).queryList()?.FirstOrDefault()!;
    }
}
