using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using mooSQL.data;
using sailflow.data;
using sailflow.hosting;
using sailflow.storage;
using sailflow.utils;

namespace sailflow.data.Storage;

/// <summary>
/// 默认 <see cref="IProcessInstanceStorage"/>：kit 首参；状态热点列更新。
/// </summary>
public class DefaultProcessInstanceStorage : IProcessInstanceStorage
{
    readonly ISailClock _clock;

    /// <summary>使用默认 UTC 时钟。</summary>
    public DefaultProcessInstanceStorage() : this(StorageUtcSailClock.Instance)
    {
    }

    /// <summary>使用指定时钟。</summary>
    public DefaultProcessInstanceStorage(ISailClock clock)
    {
        _clock = clock ?? StorageUtcSailClock.Instance;
    }

    public virtual ProcessInstanceEntity GetById(SQLBuilder kit, string processInstanceId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return null!;
        return kit.findRowById<ProcessInstanceEntity>(processInstanceId.Trim());
    }

    public virtual string Insert(SQLBuilder kit, ProcessInstanceEntity entity)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (entity == null)
            throw new ArgumentNullException(nameof(entity));
        var newId = kit.useRepo<ProcessInstanceEntity, string>().InsertReturnId(entity);
        entity.ProcessInstanceId = newId;
        return newId;
    }

    public virtual void Update(SQLBuilder kit, ProcessInstanceEntity entity)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (entity == null)
            throw new ArgumentNullException(nameof(entity));
        kit.useRepo<ProcessInstanceEntity>().Update(entity);
    }

    public virtual void DeleteById(SQLBuilder kit, string processInstanceId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return;
        kit.useRepo<ProcessInstanceEntity, string>().DeleteById(processInstanceId.Trim());
    }

    public virtual int UpdateState(
        SQLBuilder kit,
        string processInstanceId,
        short newState,
        string updatedUserId = null,
        string updatedUserName = null,
        DateTime? endedDateTime = null,
        string endedUserId = null,
        string endedUserName = null,
        short? expectedCurrentState = null,
        IReadOnlyList<short> expectedCurrentStates = null,
        byte? recordStatusInvalid = null,
        bool clearEnded = false)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return 0;

        var clip = kit.useClip();
        clip.setTable<ProcessInstanceEntity>(out var pi)
            .set(() => pi.ProcessState, newState)
            .set(() => pi.UpdatedDateTime, _clock.Now)
            .where(() => pi.ProcessInstanceId, processInstanceId.Trim());

        if (expectedCurrentStates != null && expectedCurrentStates.Count > 0)
        {
            var states = expectedCurrentStates
                .Select(s => (short?)s)
                .ToArray();
            clip.whereIn(() => pi.ProcessState, states);
        }
        else if (expectedCurrentState != null)
        {
            clip.where(() => pi.ProcessState, expectedCurrentState.Value);
        }

        if (!string.IsNullOrWhiteSpace(updatedUserId))
            clip.set(() => pi.UpdatedUserId, updatedUserId);
        if (!string.IsNullOrWhiteSpace(updatedUserName))
            clip.set(() => pi.UpdatedUserName, updatedUserName);

        if (clearEnded)
        {
            clip.setToNull(() => pi.EndedDateTime)
                .setToNull(() => pi.EndedUserId)
                .setToNull(() => pi.EndedUserName);
        }
        else if (endedDateTime != null)
        {
            clip.set(() => pi.EndedDateTime, endedDateTime.Value);
            if (!string.IsNullOrWhiteSpace(endedUserId))
                clip.set(() => pi.EndedUserId, endedUserId);
            if (!string.IsNullOrWhiteSpace(endedUserName))
                clip.set(() => pi.EndedUserName, endedUserName);
        }

        if (recordStatusInvalid != null)
            clip.set(() => pi.RecordStatusInvalid, recordStatusInvalid.Value);

        return clip.doUpdate();
    }

    public virtual int DiscardByVersion(
        SQLBuilder kit,
        string bizPK,
        string processId,
        string version,
        string updatedUserId,
        string updatedUserName)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));

        var clip = kit.useClip();
        clip.setTable<ProcessInstanceEntity>(out var pi)
            .set(() => pi.ProcessState, (short)ProcessStateEnum.Discarded)
            .set(() => pi.RecordStatusInvalid, (byte)1)
            .set(() => pi.UpdatedDateTime, _clock.Now)
            .set(() => pi.UpdatedUserId, updatedUserId)
            .set(() => pi.UpdatedUserName, updatedUserName)
            .where(() => pi.BizPK, bizPK)
            .where(() => pi.ProcessId, processId)
            .where(() => pi.Version, version);
        return clip.doUpdate();
    }

    public virtual IList<ProcessInstanceEntity> ListSuspendedByInvokedActivity(
        SQLBuilder kit,
        string invokedActivityInstanceId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(invokedActivityInstanceId))
            return new List<ProcessInstanceEntity>();

        var clip = kit.useClip();
        clip.from<ProcessInstanceEntity>(out var pi)
            .where(() => pi.InvokedActInstanceId, invokedActivityInstanceId.Trim())
            .where(() => pi.ProcessState, (short)ProcessStateEnum.Suspended)
            .orderByDesc(() => pi.CreatedDateTime);
        return clip.select(pi).queryList()?.ToList() ?? new List<ProcessInstanceEntity>();
    }

    public virtual async Task<ProcessInstanceEntity> GetByIdAsync(
        SQLBuilder kit,
        string processInstanceId,
        CancellationToken cancellationToken = default)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return null!;

        var clip = kit.useClip();
        clip.from<ProcessInstanceEntity>(out var pi)
            .where(() => pi.ProcessInstanceId, processInstanceId.Trim());
        var list = await clip.select(pi).take(1).queryListAsync(cancellationToken).ConfigureAwait(false);
        return list?.FirstOrDefault();
    }

    public virtual ProcessInstanceEntity GetByVersion(SQLBuilder kit, string processId, string version)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clip = kit.useClip();
        clip.from<ProcessInstanceEntity>(out var pi)
            .where(() => pi.ProcessId, processId)
            .where(() => pi.Version, version)
            .orderByDesc(() => pi.CreatedDateTime);
        return clip.select(pi).take(1).queryList()?.FirstOrDefault();
    }

    public virtual IList<ProcessInstanceEntity> ListByProcessAndVersion(
        SQLBuilder kit,
        string processId,
        string version)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clip = kit.useClip();
        clip.from<ProcessInstanceEntity>(out var pi)
            .where(() => pi.ProcessId, processId)
            .where(() => pi.Version, version)
            .orderByDesc(() => pi.CreatedDateTime);
        return clip.select(pi).queryList()?.ToList() ?? new List<ProcessInstanceEntity>();
    }

    public virtual ProcessInstanceEntity GetCurrentValid(
        SQLBuilder kit,
        string bizPK,
        string processId,
        string version)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clip = kit.useClip();
        clip.from<ProcessInstanceEntity>(out var pi)
            .where(() => pi.BizPK, bizPK)
            .where(() => pi.ProcessId, processId)
            .where(() => pi.Version, version)
            .where(() => pi.RecordStatusInvalid, (byte)0)
            .orderByDesc(() => pi.CreatedDateTime);
        return clip.select(pi).take(1).queryList()?.FirstOrDefault();
    }

    public virtual IList<ProcessInstanceEntity> ListValidByBiz(SQLBuilder kit, string bizPK)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clip = kit.useClip();
        clip.from<ProcessInstanceEntity>(out var pi)
            .where(() => pi.BizPK, bizPK)
            .where(() => pi.RecordStatusInvalid, (byte)0)
            .orderByDesc(() => pi.CreatedDateTime);
        return clip.select(pi).queryList()?.ToList() ?? new List<ProcessInstanceEntity>();
    }

    public virtual IList<ProcessInstanceEntity> ListValidByBizProcessVersion(
        SQLBuilder kit,
        string bizPK,
        string processId,
        string version)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clip = kit.useClip();
        clip.from<ProcessInstanceEntity>(out var pi)
            .where(() => pi.BizPK, bizPK)
            .where(() => pi.ProcessId, processId)
            .where(() => pi.Version, version)
            .where(() => pi.RecordStatusInvalid, (byte)0)
            .orderByDesc(() => pi.CreatedDateTime);
        return clip.select(pi).queryList()?.ToList() ?? new List<ProcessInstanceEntity>();
    }

    public virtual IList<ProcessInstanceEntity> ListValidSubProcess(
        SQLBuilder kit,
        string bizPK,
        string processId,
        string subProcessId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clip = kit.useClip();
        clip.from<ProcessInstanceEntity>(out var pi)
            .where(() => pi.BizPK, bizPK)
            .where(() => pi.ProcessId, processId)
            .where(() => pi.SubProcessId, subProcessId)
            .where(() => pi.RecordStatusInvalid, (byte)0)
            .orderByDesc(() => pi.CreatedDateTime);
        return clip.select(pi).queryList()?.ToList() ?? new List<ProcessInstanceEntity>();
    }

    public virtual IList<ProcessInstanceEntity> ListValidSubProcessByInvokedActivity(
        SQLBuilder kit,
        string bizPK,
        string processId,
        string invokedActivityId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(invokedActivityId))
            return new List<ProcessInstanceEntity>();

        var clip = kit.useClip();
        clip.from<ProcessInstanceEntity>(out var pi)
            .where(() => pi.BizPK, bizPK)
            .where(() => pi.ProcessId, processId)
            .where(() => pi.InvokedActivityId, invokedActivityId.Trim())
            .where(() => pi.SubProcessType, (short)SubProcessTypeEnum.Nested)
            .where(() => pi.RecordStatusInvalid, (byte)0)
            .orderByDesc(() => pi.CreatedDateTime);
        return clip.select(pi).queryList()?.ToList() ?? new List<ProcessInstanceEntity>();
    }

    public virtual IList<ProcessInstanceEntity> ListOpenSubProcessByInvoked(
        SQLBuilder kit,
        string invokedActivityInstanceId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(invokedActivityInstanceId))
            return new List<ProcessInstanceEntity>();

        var clip = kit.useClip();
        clip.from<ProcessInstanceEntity>(out var pi)
            .where(() => pi.InvokedActInstanceId, invokedActivityInstanceId.Trim())
            .where(() => pi.RecordStatusInvalid, (byte)0)
            .whereIn(() => pi.ProcessState, new short?[]
            {
                (short)ProcessStateEnum.Ready,
                (short)ProcessStateEnum.Running,
                (short)ProcessStateEnum.Suspended
            })
            .orderByDesc(() => pi.CreatedDateTime);
        return clip.select(pi).queryList()?.ToList() ?? new List<ProcessInstanceEntity>();
    }

    public virtual IList<ProcessInstanceEntity> ListValidReadyOrRunning(
        SQLBuilder kit,
        string bizPK,
        string processId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clip = kit.useClip();
        clip.from<ProcessInstanceEntity>(out var pi)
            .where(() => pi.BizPK, bizPK)
            .where(() => pi.ProcessId, processId)
            .where(() => pi.RecordStatusInvalid, (byte)0)
            .whereIn(() => pi.ProcessState, new short?[]
            {
                (short)ProcessStateEnum.Ready,
                (short)ProcessStateEnum.Running
            })
            .orderByDesc(() => pi.CreatedDateTime);
        return clip.select(pi).queryList()?.ToList() ?? new List<ProcessInstanceEntity>();
    }

    public virtual IList<ProcessInstanceEntity> ListCompletedByInvoked(
        SQLBuilder kit,
        string invokedActivityInstanceId,
        string invokedActivityId)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        var clip = kit.useClip();
        clip.from<ProcessInstanceEntity>(out var pi)
            .where(() => pi.InvokedActInstanceId, invokedActivityInstanceId)
            .where(() => pi.InvokedActivityId, invokedActivityId)
            .where(() => pi.RecordStatusInvalid, (byte)0)
            .where(() => pi.ProcessState, (short)ProcessStateEnum.Completed)
            .orderByDesc(() => pi.CreatedDateTime);
        return clip.select(pi).queryList()?.ToList() ?? new List<ProcessInstanceEntity>();
    }

    public virtual int CompleteJobTimerIfReady(SQLBuilder kit, string processInstanceId, DateTime jobDoneAtUtc)
    {
        if (kit == null)
            throw new ArgumentNullException(nameof(kit));
        if (string.IsNullOrWhiteSpace(processInstanceId))
            return 0;

        var clip = kit.useClip();
        clip.setTable<ProcessInstanceEntity>(out var pi)
            .set(() => pi.JobTimerStatus, (short)JobTimerStatusEnum.Completed)
            .set(() => pi.JobDoneAt, jobDoneAtUtc)
            .where(() => pi.ProcessInstanceId, processInstanceId.Trim())
            .where(() => pi.JobTimerStatus, (short)JobTimerStatusEnum.Ready);
        return clip.doUpdate();
    }
}
