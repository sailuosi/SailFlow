<script setup lang="ts">
import { nextTick, onMounted, ref, shallowRef } from 'vue';
import { useRoute } from 'vue-router';
import { BpmnModeler, EMPTY_BPMN_XML } from '@sailflow/designer-core';
import { openSailConfig } from '@sail/designer/openSailConfig';
import { setDesignerProcessMeta } from '@sail/bpmn/ui/designerContext';
import SailNodeConfigDialog from '@sail/components/designer/nodeConfig/SailNodeConfigDialog.vue';
import SailTransitionConfigDialog from '@sail/components/designer/transitionConfig/SailTransitionConfigDialog.vue';
import SailAssigneeParamsDialog from '@sail/components/designer/assignee/SailAssigneeParamsDialog.vue';
import SailElementConfigDialog from '@sail/components/designer/elementConfig/SailElementConfigDialog.vue';
import SailBasicPropsDialog from '@sail/components/designer/elementConfig/SailBasicPropsDialog.vue';
import ExpressionEditorDialog from '@sail/components/designer/ExpressionEditorDialog.vue';
import FormPickerDialog from '@sail/components/designer/FormPickerDialog.vue';
import PerformerPickerDialog from '@sail/components/handle/PerformerPickerDialog.vue';
import { newProcessXml, queryProcessFile, saveProcessFile } from '../api/demo';

const route = useRoute();
const modelerRef = shallowRef<InstanceType<typeof BpmnModeler> | null>(null);
const processId = ref((route.query.processId as string) || 'b1e0e001-5eed-4000-8000-0000000000d1');
const processName = ref('Demo Linear');
const processCode = ref('DEMO_LINEAR');
const version = ref((route.query.version as string) || '1');
const xml = ref(EMPTY_BPMN_XML);
const message = ref('');
const error = ref('');
const ready = ref(false);
const selectionIds = ref<string[]>([]);

function syncMeta() {
  setDesignerProcessMeta({
    processId: processId.value,
    version: version.value,
  });
}

async function load() {
  error.value = '';
  try {
    const res = await queryProcessFile(processId.value, version.value);
    const entity = res.entity;
    if (!entity?.xmlContent && !entity?.XmlContent) {
      message.value = 'definition missing, loaded empty canvas';
      xml.value = EMPTY_BPMN_XML;
    } else {
      xml.value = entity.xmlContent || entity.XmlContent;
      processName.value = entity.processName || entity.ProcessName || processName.value;
      processCode.value = entity.processCode || entity.ProcessCode || processCode.value;
      message.value = `loaded ${processId.value}@${version.value}`;
    }
    syncMeta();
    ready.value = false;
    await nextTick();
    ready.value = true;
  } catch (e: any) {
    error.value = e?.message || String(e);
    xml.value = EMPTY_BPMN_XML;
    syncMeta();
    ready.value = true;
  }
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
  await nextTick();
  ready.value = true;
  message.value = `new ${processId.value}`;
}

async function save() {
  error.value = '';
  try {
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
    message.value = `saved ${processId.value}@${version.value}`;
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

function onSelectionChanged(ids: string[]) {
  selectionIds.value = ids || [];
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
    message.value = '请先选中一个节点或连线';
    return;
  }
  openSailConfig(store, id);
}

onMounted(load);
</script>

<template>
  <div>
    <section class="panel">
      <h2>设计器壳（本 demo 独占）</h2>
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
        <button type="button" @click="save">Save</button>
      </div>
      <p class="msg">{{ message }}</p>
      <p v-if="error" class="msg err">{{ error }}</p>
    </section>

    <section class="panel designer">
      <BpmnModeler
        v-if="ready"
        ref="modelerRef"
        :xml="xml"
        :show-properties-panel="false"
        style="height: 70vh; min-height: 480px"
        @selection.changed="onSelectionChanged"
        @configure="onConfigure"
      />
    </section>

    <PerformerPickerDialog />
    <FormPickerDialog />
    <ExpressionEditorDialog />
    <SailNodeConfigDialog />
    <SailTransitionConfigDialog />
    <SailAssigneeParamsDialog />
    <SailElementConfigDialog />
    <SailBasicPropsDialog />
  </div>
</template>

<style scoped>
.designer { padding: 0; overflow: hidden; }
.designer :deep(.bpmn-modeler),
.designer :deep(.bpmn-root) {
  height: 70vh;
  min-height: 480px;
}
</style>
