import type { ResolvedFormBind } from './types';

export type BizFormPanelPropsInput = {
  bizPk: string;
  bizChannel: string;
  processInstance: Record<string, unknown> | null;
  task: Record<string, unknown> | null;
  formBind: ResolvedFormBind | null;
  nodePolicy: Record<string, unknown> | null;
  fieldModes: Record<string, string>;
  fieldPermissions: unknown[];
  buttonsSetting: unknown[];
  opinionWall: Record<string, unknown> | null;
  opinionPolicy: Record<string, unknown> | null;
  currentAssignees: unknown[];
  removableAssignees: unknown[];
  nextNodes: Record<string, unknown>[];
  previousNodes: Record<string, unknown>[];
  activityInstances: Record<string, unknown>[];
  canHandle: boolean;
  isOwner: boolean;
};

function pick(row: Record<string, unknown> | null | undefined, ...keys: string[]) {
  if (!row) return undefined;
  for (const k of keys) {
    if (row[k] != null && row[k] !== '') return row[k];
  }
  return undefined;
}

/** 壳内挂载业务表单的统一 props（biz* 扁平 + 对象 + 数组） */
export function buildBizFormPanelProps(input: BizFormPanelPropsInput): Record<string, unknown> {
  const pi = input.processInstance;
  const bind = input.formBind;
  const params = (bind?.params && typeof bind.params === 'object' ? bind.params : {}) as Record<
    string,
    unknown
  >;
  const mode = String(params.mode ?? '').toLowerCase();

  let editable = false;
  if (mode === 'view' || mode === 'summary') {
    editable = false;
  } else if (mode === 'edit') {
    editable = !!input.canHandle;
  } else {
    editable = !!(input.canHandle && input.isOwner);
  }

  const processDesign = {
    processId: String(
      pick(pi, 'ProcessId', 'processId', 'ProcessDefinitionId', 'processDefinitionId') || ''
    ),
    processName: String(pick(pi, 'ProcessName', 'processName', 'AppName', 'appName') || ''),
    version: pick(pi, 'Version', 'version', 'ProcessVersion', 'processVersion') ?? null,
    formBind: bind,
    nodePolicy: input.nodePolicy,
    fieldModes: input.fieldModes,
    fieldPermissions: input.fieldPermissions,
    buttonsSetting: input.buttonsSetting,
    opinionWall: input.opinionWall,
    opinionPolicy: input.opinionPolicy
  };

  const props: Record<string, unknown> = {
    bizPk: input.bizPk,
    bizChannel: input.bizChannel,
    processInstance: pi,
    task: input.task,
    processDesign,
    currentAssignees: input.currentAssignees,
    removableAssignees: input.removableAssignees,
    nextNodes: input.nextNodes,
    previousNodes: input.previousNodes,
    activityInstances: input.activityInstances,
    params,
    editable
  };
  if (mode) props.mode = mode;
  return props;
}
