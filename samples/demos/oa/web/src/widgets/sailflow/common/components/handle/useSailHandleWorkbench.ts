import { type MaybeRefOrGetter, computed, ref, toValue, watch } from 'vue';
import { getApprovalWorkbench } from '@sail/api/runtime';
import { queryProcessFile } from '@sail/api/process';
import { useSailCurrentUser } from '@sail-dialect/adapters/currentUser';
import { pickField, unpackSailResult } from '@sail/utils/sailResult';
import { parseProcessAssets } from '@sail/utils/parseProcessAssets';
import { filterFormValuesByFields } from '@sail/utils/formCreate';
import { parseOpinionPolicyFromXml, parseOpinionWallFromXml } from '@sail/utils/parseOpinionFromXml';
import { type SailButtonSetting, defaultButtonsSetting, mergeButtonsSetting } from '@sail/bpmn/buttonsCatalog';
import type { OpinionAttitudeOpt } from '@sail/components/handle/SailOpinionWall.vue';
import { pickResolvedFormBind, type ResolvedFormBind } from '@sail/form-bind/types';

export type SailHandleWorkbenchQuery = {
  taskId?: string | null;
  processInstanceId?: string | null;
  formId?: string | null;
  /** 查询串 isDebug=1 等 */
  isDebug?: boolean;
  /** 旧深链覆盖 BizPK（timeOffId / leaveId 等） */
  bizPkOverride?: string | null;
  /** 为 true 时不请求（嵌入已有数据的面板用） */
  idle?: boolean;
};

export type SailActivityOpinion = { comment?: string; signPicUrl?: string };

export const PROCESS_STATE: Record<number, { label: string; type: 'info' | 'success' | 'warning' | 'danger' }> = {
  0: { label: '未启动', type: 'info' },
  1: { label: '就绪', type: 'info' },
  2: { label: '运行中', type: 'warning' },
  4: { label: '已完成', type: 'success' },
  5: { label: '已挂起', type: 'info' },
  6: { label: '已取消', type: 'danger' }
};

export const ACTIVITY_STATE: Record<number, string> = {
  1: '待办',
  2: '办理中',
  4: '已完成',
  5: '已挂起',
  6: '已撤销',
  7: '已退回'
};

export function field(row: Record<string, unknown> | null | undefined, ...keys: string[]) {
  return pickField(row || undefined, ...keys) ?? '';
}

function truthy(v: unknown) {
  return v === true || v === 'true' || v === 1 || v === '1';
}

/**
 * 办理工作台数据：不绑死 route，路由页与业务页都能喂 ID。
 */
export function useSailHandleWorkbench(query: MaybeRefOrGetter<SailHandleWorkbenchQuery>) {
  const { userId } = useSailCurrentUser();

  const loading = ref(false);
  const err = ref('');
  const task = ref<Record<string, unknown> | null>(null);
  const processInstance = ref<Record<string, unknown> | null>(null);
  const nextNodes = ref<Record<string, unknown>[]>([]);
  const previousNodes = ref<Record<string, unknown>[]>([]);
  const isLastTask = ref(true);
  const isDebugMode = ref(false);
  const activityInstances = ref<Record<string, unknown>[]>([]);
  const activityOpinions = ref<Record<string, SailActivityOpinion>>({});
  const processXml = ref('');
  const formConf = ref('');
  const formFieldsJson = ref('');
  const formTitle = ref('');
  const formValues = ref<Record<string, unknown>>({});
  const resolvedFormBind = ref<ResolvedFormBind | null>(null);
  const nodePolicy = ref<Record<string, unknown> | null>(null);
  const fieldPermissions = ref<any[]>([]);
  const fieldModes = ref<Record<string, string>>({});
  const ruleSetCodes = ref<string[]>([]);
  const aiConfigUuids = ref<string[]>([]);
  const buttonsSetting = ref<SailButtonSetting[]>(defaultButtonsSetting());
  const hasBackSrc = ref(false);
  const assigneeRole = ref<number | null>(null);
  const consultPending = ref(false);
  const openParticipantCount = ref(0);
  const resubmitMode = ref<'ForwardNormal' | 'ReturnToSender' | 'UserChoose'>('ReturnToSender');
  const allowWithdrawTask = ref(false);
  const allowCancelRunningProcess = ref(true);
  const printTemplateEnable = ref(false);
  const printTemplate = ref('');
  const fissionWorkbench = ref<Record<string, unknown> | null>(null);
  const displaySummary = ref('');
  const instructionHtml = ref('');
  const signEnable = ref(false);
  const reasonRequire = ref(false);
  const tracks = ref<Record<string, unknown>[]>([]);
  const opinionWall = ref<Record<string, unknown> | null>(null);
  const opinionPolicy = ref<Record<string, unknown> | null>(null);
  const removableAssignees = ref<
    Array<{
      TaskId?: string;
      UserId?: string;
      UserName?: string;
      taskId?: string;
      userId?: string;
      userName?: string;
    }>
  >([]);
  const currentAssignees = ref<
    Array<{
      TaskId?: string;
      UserId?: string;
      UserName?: string;
      taskId?: string;
      userId?: string;
      userName?: string;
    }>
  >([]);

  const opinionPolicySignFields = computed(() =>
    String(pickField(opinionPolicy.value, 'SignFields', 'signFields') || 'name,date,time')
  );
  const opinionAllowReply = computed(() => truthy(pickField(opinionPolicy.value, 'AllowReply', 'allowReply')));
  const opinionAllowAttachment = computed(() =>
    truthy(pickField(opinionPolicy.value, 'AllowAttachment', 'allowAttachment'))
  );
  const opinionRequireAuth = computed(() => truthy(pickField(opinionPolicy.value, 'RequireAuth', 'requireAuth')));
  const opinionWriteGroupKey = computed(() =>
    String(pickField(opinionPolicy.value, 'GroupKey', 'groupKey') || '').trim()
  );
  const opinionAttitudes = computed((): OpinionAttitudeOpt[] => {
    const raw = pickField(opinionPolicy.value, 'Attitudes', 'attitudes');
    if (!Array.isArray(raw)) return [];
    const out: OpinionAttitudeOpt[] = [];
    for (const row of raw) {
      if (!row || typeof row !== 'object') continue;
      const r = row as Record<string, unknown>;
      const code = String(r.code ?? r.Code ?? r.value ?? r.Value ?? '').trim();
      if (!code) continue;
      const label = String(r.label ?? r.Label ?? r.name ?? r.Name ?? code).trim() || code;
      const defaultComment = String(r.defaultComment ?? r.DefaultComment ?? '').trim() || undefined;
      out.push({ code, label, defaultComment });
    }
    return out;
  });
  const opinionShowAttitude = computed(() => {
    const show = pickField(opinionPolicy.value, 'ShowAttitude', 'showAttitude');
    const enabled = show === undefined || show === null || truthy(show);
    return enabled && opinionAttitudes.value.length > 0;
  });

  const displayTitle = computed(() => {
    return (
      String(field(processInstance.value, 'Title', 'title') || '') ||
      String(field(task.value, 'Title', 'title') || '') ||
      String(field(processInstance.value, 'ProcessName', 'processName') || '') ||
      String(field(task.value || processInstance.value, 'AppName', 'appName', 'BizChannel', 'bizChannel') || '') ||
      '流程办理'
    );
  });
  const taskTips = computed(() => String(field(task.value, 'Tips', 'tips') || '').trim());
  const taskHurry = computed(() => {
    const n = Number(field(task.value, 'Hurry', 'hurry'));
    return Number.isFinite(n) ? n : 0;
  });

  const canHandle = computed(() => {
    if (!task.value) return false;
    const assigned = String(pickField(task.value, 'SignId', 'signId') || '');
    const state = Number(pickField(task.value, 'ActivityState', 'activityState') || 0);
    return assigned === userId.value && (state === 1 || state === 2);
  });

  const canWriteOpinion = computed(() => {
    const wallOn = Boolean(opinionWall.value?.enabled || opinionWall.value?.Enabled);
    if (!wallOn || !opinionWriteGroupKey.value) return false;
    if (canHandle.value) return true;
    const starter = String(pickField(processInstance.value || {}, 'CreatedUserId', 'createdUserId') || '');
    return Boolean(starter) && starter === String(userId.value || '');
  });

  const currentDiagramActivityId = computed(() => {
    const fromTask = String(field(task.value, 'ActivityId', 'activityId') || '');
    if (fromTask) return fromTask;
    const ready = activityInstances.value.find(a => {
      const st = Number(field(a, 'ActivityState', 'activityState') || 0);
      return st === 1 || st === 2;
    });
    return String(field(ready || null, 'ActivityId', 'activityId') || '');
  });

  const attachBizId = computed(() => {
    const tid = String(field(task.value, 'Id', 'id', 'TaskId', 'taskId') || '').trim();
    if (tid) return tid;
    return String(field(processInstance.value, 'Id', 'id', 'ProcessInstanceId', 'processInstanceId') || '').trim();
  });

  const currentProcessInstanceId = computed(() =>
    String(
      field(processInstance.value, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') ||
        field(task.value, 'ProcessInstanceId', 'processInstanceId') ||
        ''
    ).trim()
  );

  const bizChannel = computed(() =>
    String(
      field(task.value || processInstance.value, 'BizChannel', 'bizChannel', 'AppName', 'appName') || ''
    )
  );

  const rawBizPk = computed(() =>
    String(field(task.value || processInstance.value, 'BizPK', 'bizPK', 'AppInstanceId', 'appInstanceId') || '').trim()
  );

  /** query 兼容旧深链；否则用 BizPK */
  const bizPk = computed(() => {
    const fromQ = String(toValue(query)?.bizPkOverride || '').trim();
    return fromQ || rawBizPk.value;
  });

  const processRunning = computed(() => {
    const st = Number(pickField(processInstance.value || {}, 'ProcessState', 'processState') || 0);
    return st === 2;
  });

  const processStateTag = computed(() => {
    const st = Number(pickField(processInstance.value || {}, 'ProcessState', 'processState') || 0);
    return PROCESS_STATE[st] || { label: `状态 ${st}`, type: 'info' as const };
  });

  const canWithdraw = computed(() => {
    if (!allowWithdrawTask.value) return false;
    if (!task.value || canHandle.value) return false;
    const ended = String(pickField(task.value, 'EndedUserId', 'endedUserId') || '');
    const taskState = Number(pickField(task.value, 'TaskState', 'taskState') || 0);
    return ended === userId.value && taskState === 4 && processRunning.value;
  });

  const canCancel = computed(() => {
    if (!allowCancelRunningProcess.value || !processRunning.value) return false;
    const starter = String(pickField(processInstance.value || {}, 'CreatedUserId', 'createdUserId') || '');
    return Boolean(starter) && starter === userId.value;
  });

  const canResend = computed(() => {
    if (!hasBackSrc.value) return false;
    if (resubmitMode.value === 'ForwardNormal' && canHandle.value) return false;
    return (
      (canHandle.value && (resubmitMode.value === 'ReturnToSender' || resubmitMode.value === 'UserChoose')) ||
      (canWithdraw.value && hasBackSrc.value)
    );
  });

  const showApproveByPolicy = computed(() => {
    if (!canHandle.value) return false;
    if (!hasBackSrc.value) return true;
    return resubmitMode.value === 'ForwardNormal' || resubmitMode.value === 'UserChoose';
  });

  const canClose = computed(() => {
    if (!processRunning.value || !task.value) return false;
    return !canCancel.value;
  });
  const canJump = computed(() => processRunning.value && Boolean(task.value));

  const nextNodeHint = computed(() => {
    if (!nextNodes.value.length) return '';
    const parts = nextNodes.value.map(n => {
      const name = String(
        pickField(n, 'ActivityName', 'activityName', 'Name', 'name') ||
          pickField(n, 'ActivityId', 'activityId') ||
          '节点'
      );
      const users = (pickField(n, 'Users', 'users') as Record<string, unknown>[] | undefined) || [];
      const names = users
        .map(u => String(pickField(u, 'UserName', 'userName', 'Account', 'account') || ''))
        .filter(Boolean);
      if (names.length) return `${name}：${names.join('、')}`;
      const needs = pickField(n, 'IsNeedToBeSelectedByUser', 'isNeedToBeSelectedByUser');
      if (needs === true || needs === 'true' || needs === 1) return `${name}：待指定办理人`;
      return `${name}：按策略自动算人`;
    });
    return `下一个节点的审批人 · ${parts.join('；')}`;
  });

  const starterInitial = computed(() => {
    const name = String(field(processInstance.value, 'CreatedUserName', 'createdUserName') || '');
    return name ? name.slice(0, 1) : '?';
  });

  async function loadProcessAssets() {
    ruleSetCodes.value = [];
    aiConfigUuids.value = [];
    processXml.value = '';
    const processId = String(
      field(processInstance.value, 'ProcessId', 'processId') || field(task.value, 'ProcessId', 'processId') || ''
    );
    if (!processId) return;
    const version = String(
      field(processInstance.value, 'Version', 'version') || field(task.value, 'Version', 'version') || '1'
    );
    try {
      const data = await queryProcessFile({ ProcessId: processId, Version: version });
      if ((data?.Status ?? data?.status) === -1) return;
      const file = (data?.Entity ?? data?.entity ?? data) as Record<string, unknown>;
      const xml = String(pickField(file, 'XmlContent', 'xmlContent') || '');
      processXml.value = xml;
      const refs = parseProcessAssets(xml);
      ruleSetCodes.value = refs.ruleSetCodes;
      aiConfigUuids.value = refs.aiConfigUuids;
    } catch {
      /* ignore */
    }
  }

  function parseActivityOpinions(raw: unknown) {
    const nextOpinions: Record<string, SailActivityOpinion> = {};
    if (!raw || typeof raw !== 'object' || Array.isArray(raw)) return nextOpinions;
    Object.entries(raw as Record<string, Record<string, unknown>>).forEach(([k, v]) => {
      if (!k || !v || typeof v !== 'object') return;
      nextOpinions[k] = {
        comment: String(pickField(v, 'Comment', 'comment') || '') || undefined,
        signPicUrl: String(pickField(v, 'SignPicUrl', 'signPicUrl') || '') || undefined
      };
    });
    return nextOpinions;
  }

  function parseFormValues(raw: unknown) {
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
    return filterFormValuesByFields(parsed, formFieldsJson.value);
  }

  function applyFormMeta(entity: Record<string, unknown>) {
    const formMeta = (pickField(entity, 'FormConf', 'formConf') as Record<string, unknown>) || null;
    if (formMeta) {
      formConf.value = String(pickField(formMeta, 'conf', 'Conf') || '');
      formFieldsJson.value = String(pickField(formMeta, 'fieldsJson', 'FieldsJson') || '');
      formTitle.value = String(pickField(formMeta, 'formName', 'FormName') || '');
    } else {
      formConf.value = '';
      formFieldsJson.value = '';
      formTitle.value = '';
    }
    resolvedFormBind.value = pickResolvedFormBind(pickField(entity, 'ResolvedFormBind', 'resolvedFormBind'));
    formValues.value = parseFormValues(pickField(entity, 'FormValues', 'formValues'));
    fieldPermissions.value = (pickField(entity, 'FieldPermissions', 'fieldPermissions') as any[]) || [];
    const modesRaw = pickField(entity, 'FieldModes', 'fieldModes');
    fieldModes.value =
      modesRaw && typeof modesRaw === 'object' && !Array.isArray(modesRaw) ? (modesRaw as Record<string, string>) : {};
  }

  function applyTaskPolicy(entity: Record<string, unknown>, q: SailHandleWorkbenchQuery) {
    const backSrcId = String(pickField(entity, 'BackSrcActInstanceId', 'backSrcActInstanceId') || '').trim();
    hasBackSrc.value = Boolean(truthy(pickField(entity, 'HasBackSrc', 'hasBackSrc')) || backSrcId);
    const roleRaw = pickField(entity, 'AssigneeRole', 'assigneeRole');
    assigneeRole.value = roleRaw === null || roleRaw === undefined || roleRaw === '' ? null : Number(roleRaw);
    consultPending.value = truthy(pickField(entity, 'ConsultPending', 'consultPending'));
    openParticipantCount.value = Number(pickField(entity, 'OpenParticipantCount', 'openParticipantCount') || 0);
    const mode = String(pickField(entity, 'ResubmitMode', 'resubmitMode') || 'ReturnToSender');
    resubmitMode.value = mode === 'ForwardNormal' || mode === 'UserChoose' ? mode : 'ReturnToSender';
    nextNodes.value =
      (pickField<Record<string, unknown>[]>(entity, 'NextNodes', 'nextNodes') as Record<string, unknown>[]) || [];
    previousNodes.value =
      (pickField<Record<string, unknown>[]>(entity, 'PreviousNodes', 'previousNodes') as Record<string, unknown>[]) ||
      [];
    const lastRaw = pickField(entity, 'IsLastTask', 'isLastTask');
    isLastTask.value = !(lastRaw === false || lastRaw === 'false');
    isDebugMode.value = Boolean(q.isDebug) || truthy(pickField(entity, 'IsDebug', 'isDebug'));
  }

  function applyExtraAndOpinion(entity: Record<string, unknown>) {
    const rawButtons = pickField<SailButtonSetting[]>(entity, 'ButtonsSetting', 'buttonsSetting');
    buttonsSetting.value = Array.isArray(rawButtons) ? mergeButtonsSetting(rawButtons) : defaultButtonsSetting();
    const extra = (pickField(entity, 'Extra', 'extra') as Record<string, unknown>) || {};
    allowWithdrawTask.value = truthy(pickField(extra, 'AllowWithdrawTask', 'allowWithdrawTask'));
    const allowCancelRaw = pickField(extra, 'AllowCancelRunningProcess', 'allowCancelRunningProcess');
    allowCancelRunningProcess.value =
      allowCancelRaw === undefined || allowCancelRaw === null ? true : truthy(allowCancelRaw);
    printTemplateEnable.value = truthy(pickField(extra, 'PrintTemplateEnable', 'printTemplateEnable'));
    printTemplate.value = String(pickField(extra, 'PrintTemplate', 'printTemplate') || '');
    displaySummary.value = String(pickField(entity, 'Summary', 'summary') || '');
    instructionHtml.value = String(pickField(entity, 'InstructionHtml', 'instructionHtml') || '').trim();
    const policy = (pickField(entity, 'NodePolicy', 'nodePolicy') as Record<string, unknown>) || {};
    nodePolicy.value = Object.keys(policy).length ? policy : null;
    signEnable.value = truthy(pickField(policy, 'SignEnable', 'signEnable'));
    reasonRequire.value = truthy(pickField(policy, 'ReasonRequire', 'reasonRequire'));
    opinionWall.value = (pickField(entity, 'OpinionWall', 'opinionWall') as Record<string, unknown>) || null;
    opinionPolicy.value = (pickField(entity, 'OpinionPolicy', 'opinionPolicy') as Record<string, unknown>) || null;
    const removableRaw = pickField(entity, 'RemovableAssignees', 'removableAssignees');
    removableAssignees.value = Array.isArray(removableRaw) ? (removableRaw as typeof removableAssignees.value) : [];
    const currentRaw = pickField(entity, 'CurrentAssignees', 'currentAssignees');
    currentAssignees.value = Array.isArray(currentRaw) ? (currentRaw as typeof currentAssignees.value) : [];
  }

  async function applyWorkbenchEntity(entity: Record<string, unknown>, q: SailHandleWorkbenchQuery) {
    task.value = (pickField(entity, 'Task', 'task') as Record<string, unknown>) || null;
    processInstance.value =
      (pickField(entity, 'ProcessInstance', 'processInstance') as Record<string, unknown>) || null;
    applyTaskPolicy(entity, q);
    activityInstances.value =
      (pickField<Record<string, unknown>[]>(entity, 'ActivityInstances', 'activityInstances') as Record<
        string,
        unknown
      >[]) || [];
    tracks.value =
      (pickField<Record<string, unknown>[]>(entity, 'Tracks', 'tracks') as Record<string, unknown>[]) || [];
    activityOpinions.value = parseActivityOpinions(pickField(entity, 'ActivityOpinions', 'activityOpinions'));
    applyFormMeta(entity);
    applyExtraAndOpinion(entity);
    fissionWorkbench.value = (pickField(entity, 'Fission', 'fission') as Record<string, unknown>) || null;
    await loadProcessAssets();
    if (!opinionWall.value) {
      const wall = parseOpinionWallFromXml(processXml.value);
      if (wall) opinionWall.value = wall as unknown as Record<string, unknown>;
    }
    if (!opinionPolicy.value) {
      const activityId = String(pickField(task.value, 'ActivityId', 'activityId') || '');
      const pol = parseOpinionPolicyFromXml(processXml.value, activityId);
      if (pol) opinionPolicy.value = pol as unknown as Record<string, unknown>;
    }
  }

  async function load() {
    const q = toValue(query) || {};
    if (q.idle) {
      loading.value = false;
      err.value = '';
      return;
    }
    const taskId = String(q.taskId || '').trim() || null;
    const processInstanceId = String(q.processInstanceId || '').trim() || null;
    loading.value = true;
    err.value = '';
    try {
      if (!taskId && !processInstanceId) {
        err.value = '缺少 taskId 或 processInstanceId';
        return;
      }
      const data = await getApprovalWorkbench({
        TaskId: taskId,
        ProcessInstanceId: processInstanceId,
        FormId: q.formId ? String(q.formId) : undefined
      });
      const r = unpackSailResult<Record<string, unknown>>(data);
      if ((data?.Status ?? data?.status) === -1) {
        err.value = r.message || '加载失败';
        return;
      }
      await applyWorkbenchEntity(r.entity || {}, q);
    } catch (e: unknown) {
      err.value = e instanceof Error ? e.message : String(e);
    } finally {
      loading.value = false;
    }
  }

  watch(
    () => {
      const q = toValue(query) || {};
      return [q.taskId, q.processInstanceId, q.formId, q.isDebug, q.bizPkOverride, q.idle] as const;
    },
    () => {
      load();
    },
    { immediate: true }
  );

  return {
    loading,
    err,
    task,
    processInstance,
    nextNodes,
    previousNodes,
    isLastTask,
    isDebugMode,
    activityInstances,
    activityOpinions,
    processXml,
    formConf,
    formFieldsJson,
    formTitle,
    formValues,
    resolvedFormBind,
    nodePolicy,
    fieldPermissions,
    fieldModes,
    ruleSetCodes,
    aiConfigUuids,
    buttonsSetting,
    hasBackSrc,
    assigneeRole,
    consultPending,
    openParticipantCount,
    resubmitMode,
    printTemplateEnable,
    printTemplate,
    fissionWorkbench,
    displaySummary,
    instructionHtml,
    signEnable,
    reasonRequire,
    tracks,
    opinionWall,
    opinionPolicy,
    removableAssignees,
    currentAssignees,
    opinionPolicySignFields,
    opinionAllowReply,
    opinionAllowAttachment,
    opinionRequireAuth,
    opinionWriteGroupKey,
    opinionAttitudes,
    opinionShowAttitude,
    canWriteOpinion,
    displayTitle,
    taskTips,
    taskHurry,
    canHandle,
    currentDiagramActivityId,
    attachBizId,
    currentProcessInstanceId,
    bizChannel,
    bizPk,
    processRunning,
    processStateTag,
    canWithdraw,
    canCancel,
    canResend,
    showApproveByPolicy,
    canClose,
    canJump,
    nextNodeHint,
    starterInitial,
    load
  };
}
