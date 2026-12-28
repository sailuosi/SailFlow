using System;
using System.Collections.Generic;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.storage;

namespace sailflow.data.Storage;

/// <summary>默认 <see cref="IFissionDecisionStorage"/>。</summary>
public class DefaultFissionDecisionStorage : IFissionDecisionStorage
{
    public virtual string Insert(SQLBuilder kit, FissionDecisionEntity entity, string physicalTable = null)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (entity == null)
            throw new ArgumentNullException(nameof(entity));
        var newId = kit.insertReturnId<FissionDecisionEntity, string>(entity, physicalTable);
        entity.FissionDecisionId = newId;
        return newId;
    }

    public virtual IList<FissionDecisionEntity> ListByItem(
        SQLBuilder kit,
        string itemId,
        string physicalTable = null)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(itemId))
            return new List<FissionDecisionEntity>();
        var clip = kit.useClip();
        clip.from<FissionDecisionEntity>(physicalTable, out var row)
            .where(() => row.FissionItemId, itemId.Trim());
        return clip.select(row).queryList()?.ToList() ?? new List<FissionDecisionEntity>();
    }

    public virtual IList<FissionDecisionEntity> ListByProcessInstance(
        SQLBuilder kit,
        string processInstanceId,
        string physicalTable = null)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return new List<FissionDecisionEntity>();
        var clip = kit.useClip();
        clip.from<FissionDecisionEntity>(physicalTable, out var row)
            .where(() => row.ProcessInstanceId, processInstanceId.Trim());
        return clip.select(row).queryList()?.ToList() ?? new List<FissionDecisionEntity>();
    }
}
