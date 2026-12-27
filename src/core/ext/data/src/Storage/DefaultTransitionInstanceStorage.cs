using System;
using System.Collections.Generic;
using System.Linq;
using mooSQL.data;
using sailflow.data;
using sailflow.storage;
using sailflow.utils;

namespace sailflow.data.Storage;

/// <summary>默认 <see cref="ITransitionInstanceStorage"/>。</summary>
public class DefaultTransitionInstanceStorage : ITransitionInstanceStorage
{
    public virtual string Insert(SQLBuilder kit, TrackEntity entity, string physicalTable = null)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (entity == null)
            throw new ArgumentNullException(nameof(entity));

        var newId = kit.insertReturnId<TrackEntity, string>(entity, physicalTable);
        entity.TrackId = newId;
        return newId;
    }

    public virtual void DeleteByProcessInstance(SQLBuilder kit, string physicalTable, string processInstanceId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return;
        try
        {
            var clip = kit.useClip();
            clip.setTable<TrackEntity>(out var t)
                .useSQL(b => b.setTable(physicalTable))
                .where(() => t.ProcessInstanceId, processInstanceId.Trim())
                .doDelete();
        }
        catch
        {
            // 分表未创建时忽略
        }
    }

    public virtual IList<TrackEntity> ListWorkItemByBiz(
        SQLBuilder kit,
        string physicalTable,
        string bizPK,
        string processId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clip = kit.useClip();
        clip.from<TrackEntity>(physicalTable, out var t)
            .InnerJoin<ActivityInstanceEntity>(out var a).on(() => t.ToActInstanceId == a.ActivityInstanceId)
            .where(() => t.BizPK, bizPK)
            .where(() => t.ProcessId, processId)
            .sinkOR()
            .whereIn(() => t.ToActType, new short?[]
            {
                (short)ActivityTypeEnum.TaskNode,
                (short)ActivityTypeEnum.SubProcessNode,
                (short)ActivityTypeEnum.MultiSignNode
            })
            .where(() => a.WorkItemType, (short)1)
            .rise()
            .orderByDesc(() => t.CreatedDateTime);
        return clip.select(t).queryList()?.ToList() ?? new List<TrackEntity>();
    }

    public virtual IList<TrackEntity> ListByBizAndToActType(
        SQLBuilder kit,
        string physicalTable,
        string bizPK,
        string processId,
        short toActivityType)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clip = kit.useClip();
        clip.from<TrackEntity>(physicalTable, out var t)
            .where(() => t.BizPK, bizPK)
            .where(() => t.ProcessId, processId)
            .where(() => t.ToActType, toActivityType)
            .orderByDesc(() => t.CreatedDateTime);
        return clip.select(t).queryList()?.ToList() ?? new List<TrackEntity>();
    }

    public virtual IList<TrackEntity> ListByProcessInstance(
        SQLBuilder kit,
        string physicalTable,
        string bizPK,
        string processId,
        string processInstanceId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clip = kit.useClip();
        clip.from<TrackEntity>(physicalTable, out var t)
            .where(() => t.BizPK, bizPK)
            .where(() => t.ProcessId, processId)
            .where(() => t.ProcessInstanceId, processInstanceId)
            .orderByDesc(() => t.CreatedDateTime);
        return clip.select(t).queryList()?.ToList() ?? new List<TrackEntity>();
    }

    public virtual IList<TrackEntity> ListByFromActivityInstance(
        SQLBuilder kit,
        string physicalTable,
        string fromActivityInstanceId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clip = kit.useClip();
        clip.from<TrackEntity>(physicalTable, out var t)
            .where(() => t.FromActInstanceId, fromActivityInstanceId);
        return clip.select(t).queryList()?.ToList() ?? new List<TrackEntity>();
    }

    public virtual int InvalidateOpinionTracksByFromActivityInstance(
        SQLBuilder kit,
        string physicalTable,
        string fromActivityInstanceId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(fromActivityInstanceId))
            return 0;
        try
        {
            var rows = ListByFromActivityInstance(kit, physicalTable, fromActivityInstanceId.Trim());
            var hits = rows
                .Where(t => t != null
                    && !string.IsNullOrWhiteSpace(t.GroupKey)
                    && (t.RecordStatusInvalid == null || t.RecordStatusInvalid == 0)
                    && !string.IsNullOrWhiteSpace(t.TrackId))
                .ToList();
            if (hits.Count == 0)
                return 0;

            var n = 0;
            foreach (var row in hits)
            {
                var clip = kit.useClip();
                clip.setTable<TrackEntity>(out var t)
                    .useSQL(b => b.setTable(physicalTable))
                    .where(() => t.TrackId, row.TrackId)
                    .set(() => t.RecordStatusInvalid, (byte)1);
                n += clip.doUpdate();
            }
            return n;
        }
        catch
        {
            return 0;
        }
    }

    public virtual int MarkSupersededByUserGroup(
        SQLBuilder kit,
        string physicalTable,
        string processInstanceId,
        string groupKey,
        string createdUserId,
        string newTrackId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(processInstanceId)
            || string.IsNullOrWhiteSpace(groupKey)
            || string.IsNullOrWhiteSpace(createdUserId)
            || string.IsNullOrWhiteSpace(newTrackId))
            return 0;
        try
        {
            var clip = kit.useClip();
            clip.from<TrackEntity>(physicalTable, out var t)
                .where(() => t.ProcessInstanceId, processInstanceId.Trim())
                .where(() => t.GroupKey, groupKey.Trim())
                .where(() => t.CreatedUserId, createdUserId.Trim())
                .where(() => t.TrackId, newTrackId.Trim(), "<>")
                .whereIsNull(() => t.SupersededById);
            var rows = clip.select(t).queryList()?.ToList() ?? new List<TrackEntity>();
            var hits = rows
                .Where(r => r != null
                    && (r.RecordStatusInvalid == null || r.RecordStatusInvalid == 0)
                    && !string.IsNullOrWhiteSpace(r.TrackId))
                .ToList();
            if (hits.Count == 0)
                return 0;

            var n = 0;
            foreach (var row in hits)
            {
                var upd = kit.useClip();
                upd.setTable<TrackEntity>(out var x)
                    .useSQL(b => b.setTable(physicalTable))
                    .where(() => x.TrackId, row.TrackId)
                    .set(() => x.SupersededById, newTrackId.Trim());
                n += upd.doUpdate();
            }
            return n;
        }
        catch
        {
            return 0;
        }
    }

    static readonly short?[] ValidAfterGatewayStates =
    {
        (short)ActivityStateEnum.Ready,
        (short)ActivityStateEnum.Running,
        (short)ActivityStateEnum.Completed,
        (short)ActivityStateEnum.Suspended
    };

    public virtual int CountFromSplit(
        SQLBuilder kit,
        string processInstanceId,
        string splitActivityId,
        string splitActivityInstanceId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clip = kit.useClip();
        clip.from<TrackEntity>(out var ti)
            .where(() => ti.ProcessInstanceId, processInstanceId)
            .where(() => ti.FromActId, splitActivityId)
            .where(() => ti.FromActInstanceId, splitActivityInstanceId);
        var rows = clip.select(ti).queryList()?.ToList() ?? new List<TrackEntity>();
        return rows.Count(TrackKinds.IsGraphTrack);
    }

    public virtual IList<ActivityInstanceEntity> ListValidActivitiesAfterGateway(
        SQLBuilder kit,
        string splitGatewayInstanceId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clipTracks = kit.useClip();
        clipTracks.from<TrackEntity>(out var ti)
            .where(() => ti.FromActInstanceId, splitGatewayInstanceId);
        var targetIds = (clipTracks.select(ti).queryList()?.ToList() ?? new List<TrackEntity>())
            .Where(TrackKinds.IsGraphTrack)
            .Select(t => t.ToActInstanceId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (targetIds.Count == 0)
            return new List<ActivityInstanceEntity>();

        var clip = kit.useClip();
        clip.from<ActivityInstanceEntity>(out var ai)
            .whereIn(() => ai.ActivityInstanceId, targetIds)
            .whereIn(() => ai.ActivityState, ValidAfterGatewayStates);
        return clip.select(ai).queryList()?.ToList() ?? new List<ActivityInstanceEntity>();
    }
}
