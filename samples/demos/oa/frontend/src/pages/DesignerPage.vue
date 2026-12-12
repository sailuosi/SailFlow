<script setup lang="ts">
import { nextTick, onMounted, ref, shallowRef } from 'vue';
import { useRoute } from 'vue-router';
import { ElMessage } from 'element-plus';
import { BpmnModeler, EMPTY_BPMN_XML } from '@sailflow/designer-core';
import type { ProcessDesignerEngine, DesignerAlignDir } from '@sail/designer/engine';
import { alignDirToMode } from '@sail/designer/engine';
import {
  createVueModdleBridge,
  createVueModelingBridge,
  stripSfVariablesFromStore,
} from '@sail/designer/vueModdle';
import { openSailConfig } from '@sail/designer/openSailConfig';
import { setDesignerProcessMeta } from '@sail/bpmn/ui/designerContext';
import SailDesignerToolbar from '@sail/components/designer/SailDesignerToolbar.vue';
import SailNodeConfigDialog from '@sail/components/designer/nodeConfig/SailNodeConfigDialog.vue';
import SailTransitionConfigDialog from '@sail/components/designer/transitionConfig/SailTransitionConfigDialog.vue';
import SailAssigneeParamsDialog from '@sail/components/designer/assignee/SailAssigneeParamsDialog.vue';
import SailElementConfigDialog from '@sail/components/designer/elementConfig/SailElementConfigDialog.vue';
import SailBasicPropsDialog from '@sail/components/designer/elementConfig/SailBasicPropsDialog.vue';
import ExpressionEditorDialog from '@sail/components/designer/ExpressionEditorDialog.vue';
import FormPickerDialog from '@sail/components/designer/FormPickerDialog.vue';
import VariableEditorDialog from '@sail/components/designer/VariableEditorDialog.vue';
import PerformerPickerDialog from '@sail/components/handle/PerformerPickerDialog.vue';
import {
  listDefinitions,
  newProcessXml,
  queryProcessFile,
  saveProcessFile,
  type ProcessDefinition,
} from '../api/oa';

const route = useRoute();
const modelerRef = shallowRef<InstanceType<typeof BpmnModeler> | null>(null);
const engineApi = shallowRef<ProcessDesignerEngine | null>(null);
const definitions = ref<ProcessDefinition[]>([]);
const defKey = ref('timeoff');
const processId = ref((route.query.processId as string) || '');
const processName = ref('请假审批');
const processCode = ref('TIMEOFF');
const version = ref((route.query.version as string) || '1');
const xml = ref(EMPTY_BPMN_XML);
const message = ref('');
const error = ref('');
const ready = ref(false);
const selectionIds = ref<string[]>([]);
const showPropertiesPanel = ref(false);
const changeListeners = new Set<() => void>();

function syncMeta() {
  setDesignerProcessMeta({
    processId: processId.value,
    version: version.value,
  });
}

function fileBaseName() {
  return (processCode.value || processName.value || 'diagram').replace(/[^\w.-]+/g, '_') || 'diagram';
}

function notifyChange() {
  changeListeners.forEach((fn) => fn());
}

function buildEngine(): ProcessDesignerEngine {
  const m = () => modelerRef.value;
  const store = () => m()?.getStore?.();
  return {
    kind: 'vue-bpmn',
    supportsSimulation: false,
    raw: undefined,
    async importXML(xmlText: string) {
      const r = await m()!.importXML(xmlText);
      return { warnings: r?.warnings };
    },
    async exportXML() {
      return m()!.exportXML();
    },
    async exportSVG() {
      return m()!.exportSVG();
    },
    undo() {
      m()?.undo();
    },
    redo() {
      m()?.redo();
    },
    canUndo() {
      return store()?.commandStack.canUndo() ?? false;
    },
    canRedo() {
      return store()?.commandStack.canRedo() ?? false;
    },
    zoom(level) {
      if (level === 'fit-viewport') m()?.zoomFit();
      else m()?.zoom(typeof level === 'number' ? level : 0.1);
    },
    getZoom() {
      return store()?.getState().viewbox.scale ?? 1;
    },
    align(dir: DesignerAlignDir) {
      m()?.alignElements(alignDirToMode(dir));
    },
    destroy() {
      /* vue teardown */
    },
    getModelingBridge() {
      return createVueModelingBridge(store()!);
    },
    getModdleBridge() {
      return createVueModdleBridge();
    },
    openNodeConfig: () => openConfigForSelection(),
    openTransitionConfig: () => openConfigForSelection(),
    openProcessConfig: () => openProcessConfig(),
    onChange(fn) {
      changeListeners.add(fn);
      return () => changeListeners.delete(fn);
    },
  };
}

function prepareXmlExport() {
  const s = modelerRef.value?.getStore?.();
  if (s) stripSfVariablesFromStore(s);
}

function applyDefinition(d: ProcessDefinition) {
  processId.value = d.processId;
  processName.value = d.title;
  processCode.value = d.processCode;
  defKey.value = d.key;
}

async function load() {
  error.value = '';
  if (!processId.value) {
    error.value = '缺少 ProcessId';
    return;
  }
  try {
    const res = await queryProcessFile(processId.value, version.value);
    const entity = res.entity;
    if (!entity?.xmlContent && !entity?.XmlContent) {
      message.value = '定义不存在，已加载空画布';
      xml.value = EMPTY_BPMN_XML;
    } else {
      xml.value = entity.xmlContent || entity.XmlContent;
      processName.value = entity.processName || entity.ProcessName || processName.value;
      processCode.value = entity.processCode || entity.ProcessCode || processCode.value;
      message.value = `已加载 ${processId.value}@${version.value}`;
    }
    syncMeta();
    ready.value = false;
    engineApi.value = null;
    await nextTick();
    ready.value = true;
    await nextTick();
    engineApi.value = buildEngine();
  } catch (e: any) {
    error.value = e?.message || String(e);
    xml.value = EMPTY_BPMN_XML;
    syncMeta();
    ready.value = true;
    await nextTick();
    engineApi.value = buildEngine();
  }
}

async function onPickDefinition() {
  const d = definitions.value.find((x) => x.key === defKey.value);
  if (!d) return;
  applyDefinition(d);
  await load();
}

async function createNew() {
  const res = await newProcessXml();
  processId.value = res.processId;
  processName.value = res.processName;
  processCode.value = res.processCode;
  version.value = res.version;
  xml.value = res.xmlContent;
  syncMeta();
  ready.value = false;
  engineApi.value = null;
  await nextTick();
  ready.value = true;
  await nextTick();
  engineApi.value = buildEngine();
  message.value = `新建 ${processId.value}`;
}

async function save() {
  error.value = '';
  try {
    prepareXmlExport();
    const exported = await modelerRef.value?.exportXML?.();
    const content = exported?.xml || xml.value;
    await saveProcessFile({
      processId: processId.value,
      processName: processName.value,
      processCode: processCode.value,
      version: version.value,
      status: 1,
      xmlContent: content,
    });
    message.value = `已保存 ${processId.value}@${version.value}`;
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

function onSelectionChanged(ids: string[]) {
  selectionIds.value = ids || [];
  notifyChange();
}

function onStackChanged() {
  notifyChange();
}

function onConfigure(elementId: string) {
  const store = modelerRef.value?.getStore?.();
  if (!store || !elementId) return;
  openSailConfig(store, elementId);
}

function openConfigForSelection() {
  const id = selectionIds.value[0];
  const store = modelerRef.value?.getStore?.();
  if (!id || !store) {
    ElMessage.warning('请先选中一个节点或连线');
    return;
  }
  openSailConfig(store, id);
}

function openProcessConfig() {
  const store = modelerRef.value?.getStore?.();
  if (!store) {
    ElMessage.warning('设计器尚未就绪');
    return;
  }
  const proc = store.listElements().find((el: { type?: string }) => el.type === 'bpmn:Process');
  if (!proc?.id) {
    ElMessage.warning('未找到流程定义（bpmn:Process）');
    return;
  }
  openSailConfig(store, proc.id);
}

async function onToolbarImportXml(imported: string) {
  xml.value = imported;
  ready.value = false;
  engineApi.value = null;
  await nextTick();
  ready.value = true;
  await nextTick();
  engineApi.value = buildEngine();
  message.value = '已从本地文件导入';
}

onMounted(async () => {
  const res = await listDefinitions();
  definitions.value = res.items || [];
  const fromQuery = route.query.def as string | undefined;
  if (fromQuery && definitions.value.some((d) => d.key === fromQuery)) {
    defKey.value = fromQuery;
  }
  const hit = definitions.value.find((d) => d.key === defKey.value) || definitions.value[0];
  if (hit) {
    if (!processId.value) applyDefinition(hit);
    else {
      const byId = definitions.value.find((d) => d.processId === processId.value);
      if (byId) defKey.value = byId.key;
    }
  }
  await load();
});
</script>

<template>
  <div>
    <section class="panel">
      <h2>流程设计器</h2>
      <p class="muted">alias → <code>shared/designer-core</code>；本页壳与 API 为 oa demo 独占。</p>
      <div class="row">
        <label>业务定义</label>
        <select v-model="defKey" @change="onPickDefinition">
          <option v-for="d in definitions" :key="d.key" :value="d.key">{{ d.title }}</option>
        </select>
        <button class="secondary" type="button" @click="onPickDefinition">加载</button>
      </div>
      <div class="row">
        <label>ProcessId</label>
        <input v-model="processId" style="min-width: 16rem" />
        <label>Version</label>
        <input v-model="version" style="width: 4rem" />
        <label>Name</label>
        <input v-model="processName" />
        <button class="secondary" type="button" @click="load">Load</button>
        <button class="secondary" type="button" @click="createNew">New</button>
        <button class="secondary" type="button" @click="openConfigForSelection">完整配置</button>
        <button class="secondary" type="button" @click="openProcessConfig">流程属性</button>
        <button type="button" @click="save">Save</button>
      </div>
      <p class="msg">{{ message }}</p>
      <p v-if="error" class="msg err">{{ error }}</p>
    </section>

    <section class="panel designer">
      <SailDesignerToolbar
        :engine="engineApi"
        :file-base-name="fileBaseName()"
        :prepare-export="prepareXmlExport"
        :show-properties-panel="showPropertiesPanel"
        :can-toggle-properties-panel="true"
        @import-xml="onToolbarImportXml"
        @toggle-properties-panel="showPropertiesPanel = !showPropertiesPanel"
      />
      <BpmnModeler
        v-if="ready"
        ref="modelerRef"
        :xml="xml"
        :show-properties-panel="showPropertiesPanel"
        style="height: 70vh; min-height: 480px"
        v-on="{
          'selection.changed': onSelectionChanged,
          'commandStack.changed': onStackChanged,
          configure: onConfigure,
        }"
      />
    </section>

    <PerformerPickerDialog />
    <FormPickerDialog />
    <VariableEditorDialog />
    <ExpressionEditorDialog />
    <SailNodeConfigDialog />
    <SailTransitionConfigDialog />
    <SailAssigneeParamsDialog />
    <SailElementConfigDialog />
    <SailBasicPropsDialog />
  </div>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1rem; margin-bottom: 0.75rem; }
.row { display: flex; flex-wrap: wrap; gap: 0.5rem; align-items: center; margin-bottom: 0.5rem; }
input, select, button { font: inherit; padding: 0.35rem 0.6rem; border-radius: 8px; border: 1px solid #cbd5e1; }
button { background: #2563eb; color: #fff; border-color: #2563eb; cursor: pointer; }
button.secondary { background: #fff; color: #111827; border-color: #cbd5e1; }
.muted { color: #64748b; font-size: 0.92rem; }
.msg { color: #047857; } .msg.err { color: #b91c1c; }
.designer { padding: 0; overflow: hidden; }
.designer :deep(.sf-designer-toolbar) {
  border-bottom: 1px solid #e5e7eb;
  background: #fafafa;
}
.designer :deep(.bpmn-modeler),
.designer :deep(.bpmn-root) {
  height: 70vh;
  min-height: 480px;
}
</style>
