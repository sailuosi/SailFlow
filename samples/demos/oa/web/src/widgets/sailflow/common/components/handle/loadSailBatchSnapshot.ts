import { getApprovalWorkbench } from '@sail/api/runtime';
import { queryProcessFile } from '@sail/api/process';
import { pickField, unpackSailResult } from '@sail/utils/sailResult';
import { filterFormValuesByFields } from '@sail/utils/formCreate';
import {
  defaultButtonsSetting,
  mergeButtonsSetting,
  type SailButtonSetting
} from '@sail/bpmn/buttonsCatalog';
import { pickResolvedFormBind, type ResolvedFormBind } from '@sail/form-bind/types';
import { lookupBizFormRegistry } from '@sail/form-bind/bizFormRegistry';
import {
  listVisibleHandleVerbs,
  missingRequiredEditableFields,
  opinionRequireAuthOf,
  type SailHandleVerbContext
} from '@sail/components/handle/sailHandleVerbRules';

export type SailBatchSnapshot = {
  taskId: string;
  processInstanceId: string;
  task: Record<string, unknown>;
  processInstance: Record<string, unknown> | null;
  nextNodes: Record<string, unknown>[];
  previousNodes: Record<string, unknown>[];
  isLastTask: boolean;
  activityInstances: Record<string, unknown>[];
  tracks: Record<string, unknown>[];
  activityOpinions: Record<string, { comment?: string; signPicUrl?: string }>;
  processXml: string;
  formConf: string;
  formFieldsJson: string;
  formTitle: string;
  formValues: Record<string, unknown>;
  fieldPermissions: unknown[];
  fieldModes: Record<string, string>;
  resolvedFormBind: ResolvedFormBind | null;
  buttonsSetting: SailButtonSetting[];
  hasBackSrc: boolean;
  assigneeRole: number | null;
  consultPending: boolean;
  openParticipantCount: number;
  instructionHtml: string;
  signEnable: boolean;
  reasonRequire: boolean;
  opinionWall: Record<string, unknown> | null;
  opinionPolicy: Record<string, unknown> | null;
  removableAssignees: Array<Record<string, unknown>>;
  currentAssignees: Array<Record<string, unknown>>;
  nodePolicy: Record<string, unknown> | null;
  canHandle: boolean;
  showApprove: boolean;
  showWithdraw: boolean;
  showResend: boolean;
  showClose: boolean;
  showJump: boolean;
  loadError: string;
  verbs: { id: string; label: string }[];
  approveBlockReason: string;
};

function truthy(v: unknown) {
  return v === true || v === 'true' || v === 1 || v === '1';
}

function parseFormValues(raw: unknown, fieldsJson: string) {
  if (!raw || typeof raw !== 'object' || Array.isArray(raw)) return {};
  const parsed: Record<string, unknown> = {};
  Object.entries(raw as Record<string, unknown>).forEach(([k, v]) => {
    if (v === null || v === undefined) return;
    const s = String(v);
    const maybeJson =
      (s.startsWith('{') && s.endsWith('}')) ||
      (s.startsWith('[') && s.endsWith(']')) ||
      s === 'true' ||
      s === 'false' ||
      /^-?\d+(\.\d+)?$/.test(s);
    if (maybeJson) {
      try {
        parsed[k] = JSON.parse(s);
        return;
      } catch {
        /* keep string */
      }
    }
    parsed[k] = s;
  });
  return filterFormValuesByFields(parsed, fieldsJson);
}

function parseOpinions(raw: unknown) {
  const next: Record<string, { comment?: string; signPicUrl?: string }> = {};
  if (!raw || typeof raw !== 'object' || Array.isArray(raw)) return next;
  Object.entries(raw as Record<string, Record<string, unknown>>).forEach(([k, v]) => {
    if (!k || !v || typeof v !== 'object') return;
    next[k] = {
      comment: String(pickField(v, 'Comment', 'comment') || '') || undefined,
      signPicUrl: String(pickField(v, 'SignPicUrl', 'signPicUrl') || '') || undefined
    };
  });
  return next;
}

function verbContextOf(snap: Omit<SailBatchSnapshot, 'verbs' | 'approveBlockReason' | 'loadError'>): SailHandleVerbContext {
  return {
    canHandle: snap.canHandle,
    showApprove: snap.showApprove,
    showWithdraw: snap.showWithdraw,
    showResend: snap.showResend,
    showClose: snap.showClose,
    showJump: snap.showJump,
    assigneeRole: snap.assigneeRole,
    consultPending: snap.consultPending,
    buttonsSetting: snap.buttonsSetting,
    opinionPolicy: snap.opinionPolicy,
    removableAssigneeCount: snap.removableAssignees.length,
    previousNodeCount: snap.previousNodes.length
  };
}

function businessFormBound(snap: {
  resolvedFormBind: ResolvedFormBind | null;
  task: Record<string, unknown>;
  processInstance: Record<string, unknown> | null;
}) {
  const bind = snap.resolvedFormBind;
  if (bind?.view && String(bind.viewType || '').toLowerCase() === 'component') return true;
  const channel = String(
    pickField(snap.task, 'BizChannel', 'bizChannel') ||
      pickField(snap.processInstance || {}, 'BizChannel', 'bizChannel') ||
      ''
  );
  return !!lookupBizFormRegistry(channel);
}

export function approveBlockReasonOf(snap: SailBatchSnapshot) {
  if (snap.signEnable) return '本节点需要签名，请打开单笔弹窗办理';
  if (opinionRequireAuthOf(snap.opinionPolicy)) return '本节点需要身份验证，请打开单笔弹窗办理';
  if (businessFormBound(snap)) return '业务表单请打开单笔弹窗办理通过';
  const missing = missingRequiredEditableFields({
    fieldsJson: snap.formFieldsJson,
    fieldModes: snap.fieldModes,
    formValues: snap.formValues
  });
  if (missing.length) return '表单仍有必填项，请打开单笔弹窗办理';
  return '';
}

export async function loadSailBatchSnapshot(
  taskId: string,
  processInstanceId: string,
  userId: string
): Promise<SailBatchSnapshot> {
  const empty: SailBatchSnapshot = {
    taskId,
    processInstanceId,
    task: { TaskId: taskId, ProcessInstanceId: processInstanceId },
    processInstance: null,
    nextNodes: [],
    previousNodes: [],
    isLastTask: true,
    activityInstances: [],
    tracks: [],
    activityOpinions: {},
    processXml: '',
    formConf: '',
    formFieldsJson: '',
    formTitle: '',
    formValues: {},
    fieldPermissions: [],
    fieldModes: {},
    resolvedFormBind: null,
    buttonsSetting: defaultButtonsSetting(),
    hasBackSrc: false,
    assigneeRole: null,
    consultPending: false,
    openParticipantCount: 0,
    instructionHtml: '',
    signEnable: false,
    reasonRequire: false,
    opinionWall: null,
    opinionPolicy: null,
    removableAssignees: [],
    currentAssignees: [],
    nodePolicy: null,
    canHandle: false,
    showApprove: false,
    showWithdraw: false,
    showResend: false,
    showClose: false,
    showJump: false,
    loadError: '',
    verbs: [],
    approveBlockReason: ''
  };

  try {
    const data = await getApprovalWorkbench({
      TaskId: taskId || null,
      ProcessInstanceId: processInstanceId || null
    });
    const packed = unpackSailResult<Record<string, unknown>>(data);
    if ((data?.Status ?? data?.status) === -1 || !packed.entity) {
      empty.loadError = packed.message || '加载办理台失败';
      return empty;
    }
    const entity = packed.entity;
    const task = (pickField(entity, 'Task', 'task') as Record<string, unknown>) || empty.task;
    const processInstance =
      (pickField(entity, 'ProcessInstance', 'processInstance') as Record<string, unknown>) || null;
    const formMeta = (pickField(entity, 'FormConf', 'formConf') as Record<string, unknown>) || null;
    const formFieldsJson = formMeta
      ? String(pickField(formMeta, 'fieldsJson', 'FieldsJson') || '')
      : '';
    const extra = (pickField(entity, 'Extra', 'extra') as Record<string, unknown>) || {};
    const policy = (pickField(entity, 'NodePolicy', 'nodePolicy') as Record<string, unknown>) || {};
    const assigned = String(pickField(task, 'SignId', 'signId') || '');
    const state = Number(pickField(task, 'ActivityState', 'activityState') || 0);
    const canHandle = assigned === userId && (state === 1 || state === 2);
    const backSrcId = String(pickField(entity, 'BackSrcActInstanceId', 'backSrcActInstanceId') || '').trim();
    const hasBackSrc = Boolean(truthy(pickField(entity, 'HasBackSrc', 'hasBackSrc')) || backSrcId);
    const resubmitMode = String(pickField(entity, 'ResubmitMode', 'resubmitMode') || 'ReturnToSender');
    const showApprove =
      canHandle &&
      (!hasBackSrc || resubmitMode === 'ForwardNormal' || resubmitMode === 'UserChoose');
    const allowWithdraw = truthy(pickField(extra, 'AllowWithdrawTask', 'allowWithdrawTask'));
    const ended = String(pickField(task, 'EndedUserId', 'endedUserId') || '');
    const taskState = Number(pickField(task, 'TaskState', 'taskState') || 0);
    const processState = Number(pickField(processInstance || {}, 'ProcessState', 'processState') || 0);
    const processRunning = processState === 2;
    const canWithdraw =
      allowWithdraw && !canHandle && ended === userId && taskState === 4 && processRunning;
    const canResend =
      hasBackSrc &&
      !(resubmitMode === 'ForwardNormal' && canHandle) &&
      ((canHandle && (resubmitMode === 'ReturnToSender' || resubmitMode === 'UserChoose')) ||
        (canWithdraw && hasBackSrc));
    const starter = String(pickField(processInstance || {}, 'CreatedUserId', 'createdUserId') || '');
    const allowCancelRaw = pickField(extra, 'AllowCancelRunningProcess', 'allowCancelRunningProcess');
    const allowCancel =
      allowCancelRaw === undefined || allowCancelRaw === null ? true : truthy(allowCancelRaw);
    const canCancel = allowCancel && processRunning && Boolean(starter) && starter === userId;
    const roleRaw = pickField(entity, 'AssigneeRole', 'assigneeRole');
    const rawButtons = pickField<SailButtonSetting[]>(entity, 'ButtonsSetting', 'buttonsSetting');
    const modesRaw = pickField(entity, 'FieldModes', 'fieldModes');
    const lastRaw = pickField(entity, 'IsLastTask', 'isLastTask');

    const snap: SailBatchSnapshot = {
      ...empty,
      taskId: String(pickField(task, 'TaskId', 'taskId', 'Id', 'id') || taskId),
      processInstanceId: String(
        pickField(task, 'ProcessInstanceId', 'processInstanceId') ||
          pickField(processInstance || {}, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') ||
          processInstanceId
      ),
      task,
      processInstance,
      nextNodes:
        (pickField<Record<string, unknown>[]>(entity, 'NextNodes', 'nextNodes') as Record<
          string,
          unknown
        >[]) || [],
      previousNodes:
        (pickField<Record<string, unknown>[]>(entity, 'PreviousNodes', 'previousNodes') as Record<
          string,
          unknown
        >[]) || [],
      isLastTask: !(lastRaw === false || lastRaw === 'false'),
      activityInstances:
        (pickField<Record<string, unknown>[]>(entity, 'ActivityInstances', 'activityInstances') as Record<
          string,
          unknown
        >[]) || [],
      tracks:
        (pickField<Record<string, unknown>[]>(entity, 'Tracks', 'tracks') as Record<string, unknown>[]) || [],
      activityOpinions: parseOpinions(pickField(entity, 'ActivityOpinions', 'activityOpinions')),
      formConf: formMeta ? String(pickField(formMeta, 'conf', 'Conf') || '') : '',
      formFieldsJson,
      formTitle: formMeta ? String(pickField(formMeta, 'formName', 'FormName') || '') : '',
      formValues: parseFormValues(pickField(entity, 'FormValues', 'formValues'), formFieldsJson),
      fieldPermissions: (pickField(entity, 'FieldPermissions', 'fieldPermissions') as unknown[]) || [],
      fieldModes:
        modesRaw && typeof modesRaw === 'object' && !Array.isArray(modesRaw)
          ? (modesRaw as Record<string, string>)
          : {},
      resolvedFormBind: pickResolvedFormBind(pickField(entity, 'ResolvedFormBind', 'resolvedFormBind')),
      buttonsSetting: Array.isArray(rawButtons) ? mergeButtonsSetting(rawButtons) : defaultButtonsSetting(),
      hasBackSrc,
      assigneeRole:
        roleRaw === null || roleRaw === undefined || roleRaw === '' ? null : Number(roleRaw),
      consultPending: truthy(pickField(entity, 'ConsultPending', 'consultPending')),
      openParticipantCount: Number(pickField(entity, 'OpenParticipantCount', 'openParticipantCount') || 0),
      instructionHtml: String(pickField(entity, 'InstructionHtml', 'instructionHtml') || '').trim(),
      signEnable: truthy(pickField(policy, 'SignEnable', 'signEnable')),
      reasonRequire: truthy(pickField(policy, 'ReasonRequire', 'reasonRequire')),
      opinionWall: (pickField(entity, 'OpinionWall', 'opinionWall') as Record<string, unknown>) || null,
      opinionPolicy:
        (pickField(entity, 'OpinionPolicy', 'opinionPolicy') as Record<string, unknown>) || null,
      removableAssignees:
        (pickField(entity, 'RemovableAssignees', 'removableAssignees') as Array<Record<string, unknown>>) ||
        [],
      currentAssignees:
        (pickField(entity, 'CurrentAssignees', 'currentAssignees') as Array<Record<string, unknown>>) || [],
      nodePolicy: Object.keys(policy).length ? policy : null,
      canHandle,
      showApprove,
      showWithdraw: canWithdraw,
      showResend: canResend,
      showClose: processRunning && Boolean(task) && !canCancel,
      showJump: processRunning && Boolean(task),
      loadError: ''
    };

    const processId = String(
      pickField(processInstance || {}, 'ProcessId', 'processId') ||
        pickField(task, 'ProcessId', 'processId') ||
        ''
    );
    const version = String(
      pickField(processInstance || {}, 'Version', 'version') || pickField(task, 'Version', 'version') || '1'
    );
    if (processId) {
      try {
        const fileRes = await queryProcessFile({ ProcessId: processId, Version: version });
        if ((fileRes?.Status ?? fileRes?.status) !== -1) {
          const file = (fileRes?.Entity ?? fileRes?.entity ?? fileRes) as Record<string, unknown>;
          snap.processXml = String(pickField(file, 'XmlContent', 'xmlContent') || '');
        }
      } catch {
        /* 流程图失败不挡办理 */
      }
    }

    snap.verbs = listVisibleHandleVerbs(verbContextOf(snap));
    snap.approveBlockReason = approveBlockReasonOf(snap);
    return snap;
  } catch (e: unknown) {
    empty.loadError = e instanceof Error ? e.message : String(e);
    return empty;
  }
}

export function cohortKeyOf(snap: SailBatchSnapshot) {
  const processId = String(
    pickField(snap.task, 'ProcessId', 'processId') ||
      pickField(snap.processInstance || {}, 'ProcessId', 'processId') ||
      ''
  );
  const version = String(
    pickField(snap.task, 'Version', 'version') ||
      pickField(snap.processInstance || {}, 'Version', 'version') ||
      '1'
  );
  const activityId = String(pickField(snap.task, 'ActivityId', 'activityId') || '');
  return `${processId}|${version}|${activityId}`;
}

export function cohortLabelOf(snap: SailBatchSnapshot) {
  const processName = String(
    pickField(snap.processInstance || {}, 'ProcessName', 'processName') ||
      pickField(snap.task, 'ProcessName', 'processName') ||
      pickField(snap.task, 'Title', 'title') ||
      '流程'
  );
  const node = String(pickField(snap.task, 'ActivityName', 'activityName') || '当前节点');
  return `${processName} · ${node}`;
}
