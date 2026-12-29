import {
  applyFormBindJson,
  assertFormBindPcResolvable,
  createEmptyFormBindEditor,
  packFormBindJson,
  type FormBindEditorModel
} from '@sail/form-bind/formBindModel';

export type { FormBindEditorModel };

/** 流程编辑表单模型（对齐 n_flowable model/form） */
export type ProcessEditFormModel = {
  processId?: string;
  version: string;
  processName: string;
  processCode: string;
  category?: string;
  icon: string;
  description: string;
  /** 流程说明（富文本 HTML） */
  instructionHtml: string;
  visible: boolean;
  /** 流程定义调试模式（宿主 meta.debug_mode；抑制门户待办推送） */
  debugMode: boolean;
  startUserType: number;
  startUserIds: string[];
  startDeptIds: string[];
  managerUserIds: string[];
  /** 稳定业务标识 */
  businessType: string;
  /** PUBLIC | UNIT | TEMPLATE | '' */
  authType: string;
  authCode: string;
  authId: string;
  authLevel?: number | null;
  /** 10 NORMAL · 20 CUSTOM */
  formType: number;
  formId: string;
  formCustomCreatePath: string;
  formCustomViewPath: string;
  /** W-F2：办理表单绑定编辑模型（保存为 FormBindJson） */
  formBind: FormBindEditorModel;
  /** 是否已有 BPMN */
  hasBpmn: boolean;
  allowCancelRunningProcess: boolean;
  allowWithdrawTask: boolean;
  processIdRule: {
    enable: boolean;
    prefix: string;
    infix: string;
    postfix: string;
    length: number;
  };
  autoApprovalType: number;
  titleSetting: { enable: boolean; title: string };
  summarySetting: { enable: boolean; summary: string[] };
  processBeforeTriggerSetting: HttpTriggerSetting | null;
  processAfterTriggerSetting: HttpTriggerSetting | null;
  taskBeforeTriggerSetting: HttpTriggerSetting | null;
  taskAfterTriggerSetting: HttpTriggerSetting | null;
  printTemplateSetting: { enable: boolean; template: string };
  /** 流程级退回覆盖；空=节点 NodePolicy 优先 */
  sendBackTarget: '' | 'Prev' | 'Starter' | 'History';
  resubmitMode: '' | 'ForwardNormal' | 'ReturnToSender' | 'UserChoose';
  fissionMaxItems: number;
  fissionMaxLiveCohorts: number;
  fissionMaxGeneration: number;
  fissionReturnFuse: 'Auto' | 'Never' | 'RejectIfGone';
  fissionFuseSameActivity: boolean;
  fissionEnabled: boolean;
  fissionRequired: boolean;
  fissionJoinPolicy: 'WaitAll' | 'PartialRelease' | 'Threshold';
  fissionThreshold: string;
  fissionLateItemArrival: 'CatchUpThenReenter' | 'Reenter' | 'Reject';
  fissionThresholdRemainder: 'Wait' | 'PartialRelease';
};

export type HttpTriggerSetting = {
  url: string;
  header: Array<{ key: string; value: string }>;
  body: Array<{ key: string; value: string }>;
  response: Array<{ key: string; value: string }>;
};

export const FORM_TYPE_NORMAL = 10;
export const FORM_TYPE_CUSTOM = 20;

export function createEmptyProcessEditForm(): ProcessEditFormModel {
  return {
    version: '1',
    processName: '',
    processCode: '',
    category: undefined,
    icon: '',
    description: '',
    instructionHtml: '',
    visible: true,
    debugMode: false,
    startUserType: 0,
    startUserIds: [],
    startDeptIds: [],
    managerUserIds: [],
    businessType: '',
    authType: '',
    authCode: '',
    authId: '',
    authLevel: null,
    formType: FORM_TYPE_NORMAL,
    formId: '',
    formCustomCreatePath: '',
    formCustomViewPath: '',
    formBind: createEmptyFormBindEditor(),
    hasBpmn: false,
    allowCancelRunningProcess: true,
    allowWithdrawTask: false,
    processIdRule: { enable: false, prefix: '', infix: '', postfix: '', length: 5 },
    autoApprovalType: 0,
    titleSetting: { enable: false, title: '' },
    summarySetting: { enable: false, summary: [] },
    processBeforeTriggerSetting: null,
    processAfterTriggerSetting: null,
    taskBeforeTriggerSetting: null,
    taskAfterTriggerSetting: null,
    printTemplateSetting: { enable: false, template: '' },
    sendBackTarget: '',
    resubmitMode: '',
    fissionMaxItems: 200,
    fissionMaxLiveCohorts: 32,
    fissionMaxGeneration: 8,
    fissionReturnFuse: 'Auto',
    fissionFuseSameActivity: true,
    fissionEnabled: false,
    fissionRequired: false,
    fissionJoinPolicy: 'WaitAll',
    fissionThreshold: '100%',
    fissionLateItemArrival: 'CatchUpThenReenter',
    fissionThresholdRemainder: 'PartialRelease'
  };
}

export function parseIdList(raw: unknown): string[] {
  if (Array.isArray(raw)) return raw.map(String);
  if (typeof raw === 'string' && raw.trim()) {
    try {
      const parsed = JSON.parse(raw);
      if (Array.isArray(parsed)) return parsed.map(String);
    } catch {
      return raw.split(/[,;\s]+/).filter(Boolean);
    }
  }
  return [];
}

export function packExtraJson(model: ProcessEditFormModel): string {
  return JSON.stringify({
    allowCancelRunningProcess: model.allowCancelRunningProcess,
    allowWithdrawTask: model.allowWithdrawTask,
    processIdRule: model.processIdRule,
    autoApprovalType: model.autoApprovalType,
    titleSetting: model.titleSetting,
    summarySetting: model.summarySetting,
    processBeforeTriggerSetting: model.processBeforeTriggerSetting,
    processAfterTriggerSetting: model.processAfterTriggerSetting,
    taskBeforeTriggerSetting: model.taskBeforeTriggerSetting,
    taskAfterTriggerSetting: model.taskAfterTriggerSetting,
    printTemplateSetting: model.printTemplateSetting,
    ...(model.sendBackTarget ? { sendBackTarget: model.sendBackTarget } : {}),
    ...(model.resubmitMode ? { resubmitMode: model.resubmitMode } : {}),
    ...(model.fissionEnabled ? { fissionEnabled: true,
      fissionMaxItems: model.fissionMaxItems,
      fissionMaxLiveCohorts: model.fissionMaxLiveCohorts,
      fissionMaxGeneration: model.fissionMaxGeneration,
      fissionReturnFuse: model.fissionReturnFuse,
      fissionFuseSameActivity: model.fissionFuseSameActivity,
    } : {}),
    ...(model.fissionEnabled && model.fissionRequired ? { fissionRequired: true } : {}),
    ...(model.fissionEnabled && model.fissionJoinPolicy && model.fissionJoinPolicy !== 'WaitAll'
      ? { fissionJoinPolicy: model.fissionJoinPolicy }
      : {}),
    ...(model.fissionEnabled && model.fissionJoinPolicy === 'Threshold' && model.fissionThreshold
      ? { fissionThreshold: model.fissionThreshold }
      : {}),
    ...(model.fissionEnabled && model.fissionLateItemArrival && model.fissionLateItemArrival !== 'CatchUpThenReenter'
      ? { fissionLateItemArrival: model.fissionLateItemArrival }
      : {}),
    ...(model.fissionEnabled &&
    model.fissionJoinPolicy === 'Threshold' &&
    model.fissionThresholdRemainder &&
    model.fissionThresholdRemainder !== 'PartialRelease'
      ? { fissionThresholdRemainder: model.fissionThresholdRemainder }
      : {})
  });
}

export function applyExtraJson(model: ProcessEditFormModel, extraJson: unknown) {
  let extra: Record<string, unknown> = {};
  if (typeof extraJson === 'string' && extraJson.trim()) {
    try {
      extra = JSON.parse(extraJson);
    } catch {
      extra = {};
    }
  } else if (extraJson && typeof extraJson === 'object') {
    extra = extraJson as Record<string, unknown>;
  }
  if (typeof extra.allowCancelRunningProcess === 'boolean') {
    model.allowCancelRunningProcess = extra.allowCancelRunningProcess;
  }
  if (typeof extra.allowWithdrawTask === 'boolean') {
    model.allowWithdrawTask = extra.allowWithdrawTask;
  }
  if (extra.processIdRule && typeof extra.processIdRule === 'object') {
    model.processIdRule = { ...model.processIdRule, ...(extra.processIdRule as object) };
  }
  if (typeof extra.autoApprovalType === 'number') {
    model.autoApprovalType = extra.autoApprovalType;
  }
  if (extra.titleSetting && typeof extra.titleSetting === 'object') {
    model.titleSetting = { ...model.titleSetting, ...(extra.titleSetting as object) };
  }
  if (extra.summarySetting && typeof extra.summarySetting === 'object') {
    model.summarySetting = { ...model.summarySetting, ...(extra.summarySetting as object) };
  }
  model.processBeforeTriggerSetting = (extra.processBeforeTriggerSetting as HttpTriggerSetting) || null;
  model.processAfterTriggerSetting = (extra.processAfterTriggerSetting as HttpTriggerSetting) || null;
  model.taskBeforeTriggerSetting = (extra.taskBeforeTriggerSetting as HttpTriggerSetting) || null;
  model.taskAfterTriggerSetting = (extra.taskAfterTriggerSetting as HttpTriggerSetting) || null;
  if (extra.printTemplateSetting && typeof extra.printTemplateSetting === 'object') {
    model.printTemplateSetting = {
      ...model.printTemplateSetting,
      ...(extra.printTemplateSetting as object)
    };
  }
  const sbt = String(extra.sendBackTarget || '').trim();
  model.sendBackTarget =
    sbt === 'Prev' || sbt === 'Starter' || sbt === 'History' ? sbt : '';
  const rsm = String(extra.resubmitMode || '').trim();
  model.resubmitMode =
    rsm === 'ForwardNormal' || rsm === 'ReturnToSender' || rsm === 'UserChoose'
      ? rsm
      : '';
  model.fissionMaxItems = Number(extra.fissionMaxItems ?? extra.FissionMaxItems ?? 200);
  model.fissionMaxLiveCohorts = Number(extra.fissionMaxLiveCohorts ?? extra.FissionMaxLiveCohorts ?? 32);
  model.fissionMaxGeneration = Number(extra.fissionMaxGeneration ?? extra.FissionMaxGeneration ?? 8);
  const fuse = extra.fissionReturnFuse ?? extra.FissionReturnFuse;
  model.fissionReturnFuse = fuse === 'Never' || fuse === 'RejectIfGone' ? fuse : 'Auto';
  model.fissionFuseSameActivity = (extra.fissionFuseSameActivity ?? extra.FissionFuseSameActivity) !== false;
  model.fissionEnabled = extra.fissionEnabled === true || extra.FissionEnabled === true;
  model.fissionRequired =
    model.fissionEnabled && (extra.fissionRequired === true || extra.FissionRequired === true);
  const joinPolicy = String(extra.fissionJoinPolicy || extra.FissionJoinPolicy || '').trim();
  model.fissionJoinPolicy =
    joinPolicy === 'PartialRelease' || joinPolicy === 'Threshold' ? joinPolicy : 'WaitAll';
  model.fissionThreshold = String(extra.fissionThreshold || extra.FissionThreshold || '100%');
  const late = String(extra.fissionLateItemArrival || extra.FissionLateItemArrival || '').trim();
  model.fissionLateItemArrival = late === 'Reenter' || late === 'Reject' ? late : 'CatchUpThenReenter';
  const remainder = String(extra.fissionThresholdRemainder || extra.FissionThresholdRemainder || '').trim();
  model.fissionThresholdRemainder = remainder === 'Wait' ? 'Wait' : 'PartialRelease';
}

export {
  applyFormBindJson,
  packFormBindJson,
  createEmptyFormBindEditor,
  assertFormBindPcResolvable
};
