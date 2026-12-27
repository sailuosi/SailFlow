/**
 * 办理动词提交载荷。单笔与批量共用同一套 Conditions / NextActivityPerformers。
 */
import {
  buttonsOperation,
  createProcessCopyto,
  type FlowCommandContextPayload
} from '@sail/api/runtime';
import { formValuesToConditionsForSubmit } from '@sail/utils/formCreate';
import { pickField, unpackSailResult } from '@sail/utils/sailResult';
import type { SailPerformer } from '@sail/types/performer';
import {
  attitudeOptionsOf,
  isVoteAttitudeModel,
  resolveBindVerbId
} from '@sail/components/handle/sailHandleVerbRules';
import type { SailButtonSetting } from '@sail/bpmn/buttonsCatalog';

export type SailVerbDecision = {
  verbId: string;
  comment?: string;
  attitude?: string;
  activityId?: string;
  performers?: SailPerformer[];
  assistPerformers?: SailPerformer[];
  informPerformers?: SailPerformer[];
  signForwardType?: string;
  summary?: string;
};

export type SailSubmitSnapshot = {
  task: Record<string, unknown>;
  processInstance?: Record<string, unknown> | null;
  formValues?: Record<string, unknown>;
  fieldModes?: Record<string, string> | null;
  opinionPolicy?: Record<string, unknown> | null;
  buttonsSetting?: SailButtonSetting[] | null;
  isLastTask?: boolean;
};

export type NextPerformerPayload = {
  UserId: string;
  UserName: string;
  GroupId?: string;
  GroupName?: string;
  GroupRole?: string;
  UnitId?: string;
  UnitCode?: string;
  UnitName?: string;
  Weight?: number;
  AssigneeRole?: number;
  ProxySignId?: string;
};

function taskField(task: Record<string, unknown>, ...keys: string[]) {
  return String(pickField(task, ...keys) || '').trim();
}

export function withPerformerList(
  activityId: string,
  list: SailPerformer[]
): Record<string, NextPerformerPayload[]> {
  const performers = (list || []).map(p => {
    const row: NextPerformerPayload = {
      UserId: p.UserId,
      UserName: p.UserName || p.UserId,
      Weight: p.Weight != null && p.Weight > 0 ? p.Weight : 1
    };
    if (p.GroupId) row.GroupId = p.GroupId;
    if (p.GroupName) row.GroupName = p.GroupName;
    if (p.GroupRole) row.GroupRole = p.GroupRole;
    if (p.UnitId) row.UnitId = p.UnitId;
    if (p.UnitCode) row.UnitCode = p.UnitCode;
    if (p.UnitName) row.UnitName = p.UnitName;
    if (p.ProxySignId) row.ProxySignId = p.ProxySignId;
    if (p.AssigneeRole != null) row.AssigneeRole = p.AssigneeRole;
    return row;
  });
  return { [activityId]: performers };
}

export function buildHandleCommandContext(
  snap: SailSubmitSnapshot,
  extra?: Partial<FlowCommandContextPayload> & {
    comment?: string;
    attitude?: string;
  }
): FlowCommandContextPayload {
  const t = snap.task || {};
  const conditions: Record<string, string> = {
    ...formValuesToConditionsForSubmit(snap.formValues, snap.fieldModes),
    ...(extra?.comment ? { comment: extra.comment } : {})
  };
  if (extra?.attitude) {
    const hit = attitudeOptionsOf(snap.opinionPolicy).find(a => a.code === extra.attitude);
    const varKey = hit?.varKey || 'opinionAttitude';
    conditions[varKey] = extra.attitude;
    conditions['sail.attitude'] = extra.attitude;
    conditions['opinionAttitude'] = extra.attitude;
  }
  const { comment: _c, attitude: _a, ...rest } = extra || {};
  return {
    BizChannel: taskField(t, 'BizChannel', 'bizChannel'),
    BizPK: taskField(t, 'BizPK', 'bizPK'),
    ProcessId: taskField(t, 'ProcessId', 'processId'),
    Version: taskField(t, 'Version', 'version') || '1',
    ProcessInstanceId:
      taskField(t, 'ProcessInstanceId', 'processInstanceId') ||
      String(
        pickField(snap.processInstance || {}, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') || ''
      ) ||
      null,
    TaskId: taskField(t, 'TaskId', 'taskId', 'Id', 'id') || null,
    ActivityInstanceId: taskField(t, 'ActivityInstanceId', 'activityInstanceId') || null,
    Conditions: conditions,
    ...rest
  };
}

function currentActivityId(snap: SailSubmitSnapshot, fallback: string) {
  return taskField(snap.task, 'ActivityId', 'activityId') || fallback;
}

function actorFallback(snap: SailSubmitSnapshot) {
  return taskField(snap.task, 'SignId', 'signId') || 'system';
}

export function buildVerbSubmit(
  snap: SailSubmitSnapshot,
  decision: SailVerbDecision
): { buttonId: string; context: FlowCommandContextPayload } | { copyto: true } {
  const verb = decision.verbId;
  if (verb === 'Copyto') return { copyto: true };

  const comment = String(decision.comment || '').trim();
  let buttonId = verb;
  const extra: Partial<FlowCommandContextPayload> & { comment?: string; attitude?: string } = {};
  if (comment) extra.comment = comment;

  if (verb === 'Approve' || verb === 'VoteSubmit') {
    extra.attitude = decision.attitude;
    const clicked = isVoteAttitudeModel(snap.opinionPolicy) ? 'VoteSubmit' : 'Approve';
    buttonId = isVoteAttitudeModel(snap.opinionPolicy)
      ? clicked
      : resolveBindVerbId('Approve', decision.attitude || '', snap.opinionPolicy, snap.buttonsSetting);
    if (snap.isLastTask !== false && decision.activityId) {
      const mixed = [
        ...(decision.performers || []),
        ...(decision.assistPerformers || []),
        ...(decision.informPerformers || [])
      ];
      extra.NextActivityPerformers = withPerformerList(decision.activityId, mixed);
    }
  } else if (verb === 'SendBack' && decision.activityId) {
    const host = [...(decision.performers || [])];
    if (!host.length) {
      host.push({ UserId: actorFallback(snap), UserName: actorFallback(snap) });
    }
    extra.NextActivityPerformers = withPerformerList(decision.activityId, [
      ...host,
      ...(decision.assistPerformers || []),
      ...(decision.informPerformers || [])
    ]);
  } else if (verb === 'Jump' && decision.activityId) {
    extra.NextActivityPerformers = withPerformerList(decision.activityId, [
      ...(decision.performers || []),
      ...(decision.assistPerformers || []),
      ...(decision.informPerformers || [])
    ]);
  } else if (verb === 'SignForward') {
    const activityId = currentActivityId(snap, 'sign');
    if (decision.signForwardType === 'AddAssignee') {
      buttonId = 'AddAssignee';
      extra.NextActivityPerformers = withPerformerList(activityId, decision.performers || []);
    } else {
      extra.ControlParameterSheet = { SignForwardType: decision.signForwardType || 'SignForwardParallel' };
      extra.NextActivityPerformers = withPerformerList(activityId, decision.performers || []);
    }
  } else if (
    verb === 'Transfer' ||
    verb === 'Delegate' ||
    verb === 'Consult' ||
    verb === 'AddAssignee' ||
    verb === 'AddAssist' ||
    verb === 'AddInform' ||
    verb === 'ChangeAssignee' ||
    verb === 'RemoveAssignee' ||
    verb === 'Urge'
  ) {
    const activityId = currentActivityId(snap, verb.toLowerCase());
    const list = verb === 'Delegate' ? (decision.performers || []).slice(0, 1) : decision.performers || [];
    extra.NextActivityPerformers = withPerformerList(activityId, list);
  }

  const context = buildHandleCommandContext(snap, extra);
  context.Conditions = {
    ...(context.Conditions || {}),
    'sail.verbId': buttonId
  };
  return { buttonId, context };
}

export async function executeVerbDecision(
  snap: SailSubmitSnapshot,
  decision: SailVerbDecision,
  actor: { userId: string; userName: string }
): Promise<{ ok: boolean; message: string }> {
  const built = buildVerbSubmit(snap, decision);
  if ('copyto' in built) {
    const t = snap.task;
    const pi = snap.processInstance || {};
    const data = await createProcessCopyto({
      Targets: (decision.performers || []).map(p => ({
        UserId: p.UserId,
        UserName: p.UserName || p.UserId
      })),
      ProcessInstanceId: String(
        pickField(t, 'ProcessInstanceId', 'processInstanceId') ||
          pickField(pi, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') ||
          ''
      ),
      ProcessId: String(pickField(t, 'ProcessId', 'processId') || ''),
      ProcessName: String(pickField(pi, 'ProcessName', 'processName') || ''),
      BizPK: String(pickField(t, 'BizPK', 'bizPK') || ''),
      TaskId: String(pickField(t, 'TaskId', 'taskId', 'Id', 'id') || ''),
      TaskName: String(pickField(t, 'ActivityName', 'activityName') || ''),
      StartUserId: String(pickField(pi, 'CreatedUserId', 'createdUserId') || ''),
      CreatorId: actor.userId,
      CreatorName: actor.userName,
      Reason: decision.comment || ''
    });
    if ((data?.Status ?? data?.status) === -1) {
      return { ok: false, message: String(data?.Message || data?.message || '抄送失败') };
    }
    return { ok: true, message: '已抄送' };
  }

  const data = await buttonsOperation({
    ButtonId: built.buttonId,
    Context: built.context
  });
  const r = unpackSailResult(data);
  if ((data?.Status ?? data?.status) === -1) {
    const extra = (data?.ExtraData ?? data?.extraData ?? r.entity ?? {}) as Record<string, unknown>;
    const reason = String(extra?.reasonCode ?? extra?.ReasonCode ?? '').trim();
    const msg = reason ? `${r.message || '操作失败'}（${reason}）` : r.message || '操作失败';
    return { ok: false, message: msg };
  }
  return { ok: true, message: r.message || '已办理' };
}
