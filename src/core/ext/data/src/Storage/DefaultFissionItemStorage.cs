using System;
using System.Collections.Generic;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.storage;

namespace sailflow.data.Storage;

/// <summary>默认 <see cref="IFissionItemStorage"/>。</summary>
public class DefaultFissionItemStorage : IFissionItemStorage
{
    public virtual FissionItemEntity GetById(SQLBuilder kit, string itemId, string physicalTable = null)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(itemId))
            return null!;
        return kit.findRowById<FissionItemEntity>(itemId.Trim(), physicalTable);
    }

    public virtual string Insert(SQLBuilder kit, FissionItemEntity entity, string physicalTable = null)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (entity == null)
            throw new ArgumentNullException(nameof(entity));
        var newId = kit.insertReturnId<FissionItemEntity, string>(entity, physicalTable);
        entity.FissionItemId = newId;
        return newId;
    }

    public virtual void Update(SQLBuilder kit, FissionItemEntity entity, string physicalTable = null)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (entity == null)
            throw new ArgumentNullException(nameof(entity));
        kit.update(entity, physicalTable);
        // kit.update 可能跳过 0；冻结位必须能从 1 写回 0
        var frozen = entity.Frozen ?? (byte)0;
        var clip = kit.useClip();
        if (!string.IsNullOrWhiteSpace(physicalTable))
            kit.setTable(physicalTable.Trim());
        clip.setTable<FissionItemEntity>(out var row)
            .set(() => row.Frozen, frozen)
            .set(() => row.Generation, entity.Generation ?? 0)
            .where(() => row.FissionItemId, entity.FissionItemId);
        clip.doUpdate();
    }

    public virtual IList<FissionItemEntity> ListByProcessInstance(
        SQLBuilder kit,
        string processInstanceId,
        string physicalTable = null)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return new List<FissionItemEntity>();
        var clip = kit.useClip();
        clip.from<FissionItemEntity>(physicalTable, out var row)
            .where(() => row.ProcessInstanceId, processInstanceId.Trim());
        return clip.select(row).queryList()?.ToList() ?? new List<FissionItemEntity>();
    }

    public virtual IList<FissionItemEntity> ListByCohort(
        SQLBuilder kit,
        string cohortId,
        string physicalTable = null)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(cohortId))
            return new List<FissionItemEntity>();
        var clip = kit.useClip();
        clip.from<FissionItemEntity>(physicalTable, out var row)
            .where(() => row.FissionCohortId, cohortId.Trim());
        return clip.select(row).queryList()?.ToList() ?? new List<FissionItemEntity>();
    }
}
