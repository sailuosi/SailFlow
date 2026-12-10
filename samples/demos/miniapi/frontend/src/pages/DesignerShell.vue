<script setup lang="ts">
import { nextTick, onMounted, ref, shallowRef } from 'vue';
import { useRoute } from 'vue-router';
import { BpmnModeler, EMPTY_BPMN_XML } from '@sailflow/designer-core';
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
    ready.value = false;
    await nextTick();
    ready.value = true;
  } catch (e: any) {
    error.value = e?.message || String(e);
    xml.value = EMPTY_BPMN_XML;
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
        :show-properties-panel="true"
        style="height: 70vh; min-height: 480px"
      />
    </section>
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
