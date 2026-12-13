import { is } from 'bpmn-js/lib/util/ModelUtil';
import { createElement, type ComponentChildren } from 'preact';
import { useService } from 'bpmn-js-properties-panel';
import {
  TextAreaEntry,
  isTextFieldEntryEdited
} from '@bpmn-io/properties-panel';
import {
  makeSelectOnExtension,
  makeTextAreaOnExtension,
  makeTextOnExtension
} from '../utils/panelEntries';
import { ensureChildExtension, getBo, getExtension } from '../utils/sfExtension';
import { applyLeaveJudgeAttrsToExt, mergeLeaveJudgeParamsFromExt } from '../leaveJudgeAttrs';
import { LEAVE_TYPE_OPTIONS, RESOLVE_TYPE_OPTIONS, SELECT_MODEL_OPTIONS } from '../assignee/types';

const selectModelOptions = SELECT_MODEL_OPTIONS.map(o => ({ ...o, name: o.value }));

const resolveTypeOptions = [
  { label: '（清空 / 任意）', value: '', name: '' },
  ...RESOLVE_TYPE_OPTIONS.map(o => ({ ...o, name: o.value }))
];

const leaveTypeOptions = [
  { label: '（清空）', value: '', name: '' },
  ...LEAVE_TYPE_OPTIONS.map(o => ({ ...o, name: o.value }))
];

const selectModelQuick = makeSelectOnExtension({
  id: 'sf-assignee-select-model-quick',
  label: '操作模式 selectModel',
  extensionType: 'sf:AssigneeResolve',
  prop: 'selectModel',
  options: selectModelOptions
});

const resolveTypeQuick = makeSelectOnExtension({
  id: 'sf-assignee-resolve-type-quick',
  label: '人员范围 Scope（快捷）',
  extensionType: 'sf:AssigneeResolve',
  prop: 'type',
  options: resolveTypeOptions
});

const resolveTypeEntry = makeTextOnExtension({
  id: 'sf-assignee-resolve-type',
  label: '人员范围 Scope（string）',
  description: 'Scope 注册码；空或 AnyMan=任意选人；后注册可覆盖同名 Type',
  extensionType: 'sf:AssigneeResolve',
  prop: 'type'
});

const resolveParamsEntry = makeTextAreaOnExtension({
  id: 'sf-assignee-resolve-params',
  label: '定范围 Params (JSON)',
  description: '建议用下方「结构化编辑」；高级可手改 JSON',
  extensionType: 'sf:AssigneeResolve',
  prop: 'params'
});

const leaveTypeQuick = makeSelectOnExtension({
  id: 'sf-leave-judge-type-quick',
  label: '办理模式 Type（快捷）',
  extensionType: 'sf:LeaveJudge',
  prop: 'type',
  options: leaveTypeOptions
});

const leaveTypeEntry = makeTextOnExtension({
  id: 'sf-leave-judge-type',
  label: '办理模式 Type（string）',
  description: 'Race / Collaborate / GroupRace / GroupCollaborate / Captain / 业务码',
  extensionType: 'sf:LeaveJudge',
  prop: 'type'
});

/** Leave 中间态 JSON 编辑；落盘拆为 completeRate/vetoPolicy 等属性 */
function makeLeaveParamsTextArea() {
  function Field(props: { element: unknown; id: string }) {
    const { element, id } = props;
    const modeling = useService('modeling') as {
      updateProperties: (el: unknown, props: object) => void;
    };
    const moddle = useService('moddle') as { create: (t: string, p?: object) => any };
    const debounce = useService('debounceInput');

    const getValue = () => {
      const bo = getBo(element);
      const ext = getExtension(bo, 'sf:LeaveJudge');
      return mergeLeaveJudgeParamsFromExt(ext as Record<string, unknown> | null | undefined);
    };

    const setValue = (value: string) => {
      const bo = getBo(element);
      const ext = ensureChildExtension(bo, 'sf:LeaveJudge', moddle);
      applyLeaveJudgeAttrsToExt(ext as Record<string, unknown>, value);
      return modeling.updateProperties(element, { extensionElements: bo.extensionElements });
    };

    return createElement(TextAreaEntry as never, {
      id,
      element,
      label: '办理模式 Params (JSON→属性)',
      description: '编辑 JSON；保存到节点时拆成 completeRate/vetoPolicy 等 XML 属性',
      getValue,
      setValue,
      debounce
    }) as ComponentChildren;
  }

  return (element: unknown) => ({
    id: 'sf-leave-judge-params',
    element,
    component: Field,
    isEdited: isTextFieldEntryEdited
  });
}

const leaveParamsEntry = makeLeaveParamsTextArea();

function makeParamsEditorButton(cfg: {
  id: string;
  kind: 'resolve' | 'leave';
  extensionType: string;
}) {
  function Field(props: { element: unknown; id: string }) {
    const { element } = props;
    const modeling = useService('modeling') as {
      updateProperties: (el: unknown, props: object) => void;
    };
    const moddle = useService('moddle') as { create: (t: string, p?: object) => any };

    const open = (event: Event) => {
      event.preventDefault();
      event.stopPropagation();
      const bo = getBo(element);
      const ext = getExtension(bo, cfg.extensionType);
      const type = String(ext?.type ?? '');
      const params =
        cfg.kind === 'leave'
          ? mergeLeaveJudgeParamsFromExt(ext as Record<string, unknown> | null | undefined)
          : String(ext?.params ?? '');
      import('../ui/designerEvents').then(({ designerEvents }) => {
        designerEvents.emit('assignee-params:open', {
          kind: cfg.kind,
          type,
          params,
          onConfirm: (paramsJson: string) => {
            const e = ensureChildExtension(bo, cfg.extensionType, moddle);
            if (cfg.kind === 'leave') {
              applyLeaveJudgeAttrsToExt(e as Record<string, unknown>, paramsJson);
            } else {
              e.params = paramsJson;
            }
            modeling.updateProperties(element, { extensionElements: bo.extensionElements });
          }
        });
      });
    };

    return createElement(
      'button',
      {
        type: 'button',
        class: 'sf-assignee-params-btn',
        onClick: open
      },
      '结构化编辑 Params…'
    ) as ComponentChildren;
  }

  return (element: unknown) => ({
    id: cfg.id,
    element,
    component: Field
  });
}

const resolveParamsBtn = makeParamsEditorButton({
  id: 'sf-assignee-resolve-params-btn',
  kind: 'resolve',
  extensionType: 'sf:AssigneeResolve'
});

const leaveParamsBtn = makeParamsEditorButton({
  id: 'sf-leave-judge-params-btn',
  kind: 'leave',
  extensionType: 'sf:LeaveJudge'
});

const LOW_PRIORITY = 480;

function SfAssigneePropertiesProvider(
  this: { getGroups: Function },
  propertiesPanel: { registerProvider: Function }
) {
  this.getGroups = function (element: unknown) {
    return function (groups: object[]) {
      if (is(element, 'bpmn:Task') || is(element, 'bpmn:UserTask')) {
        groups.push({
          id: 'sf-assignee-resolve',
          label: '待办人 · 定范围',
          entries: [
            selectModelQuick(element),
            resolveTypeQuick(element),
            resolveTypeEntry(element),
            resolveParamsEntry(element),
            resolveParamsBtn(element)
          ]
        });
        groups.push({
          id: 'sf-leave-judge',
          label: '待办人 · 办理模式',
          entries: [
            leaveTypeQuick(element),
            leaveTypeEntry(element),
            leaveParamsEntry(element),
            leaveParamsBtn(element)
          ]
        });
      }
      return groups;
    };
  };
  propertiesPanel.registerProvider(LOW_PRIORITY, this);
}

SfAssigneePropertiesProvider.$inject = ['propertiesPanel', 'translate'];

export const SfAssigneePropertiesProviderModule = {
  __init__: ['sfAssigneePropertiesProvider'],
  sfAssigneePropertiesProvider: ['type', SfAssigneePropertiesProvider]
};
