<script setup lang="ts">
import { computed } from 'vue';
import { useRoute } from 'vue-router';
import SailProcessHandle from '@sail/components/handle/SailProcessHandle.vue';

defineOptions({ name: 'SailProcessDetailPage' });

const route = useRoute();

function routeParam(name: string) {
  const raw = (route.params as Record<string, unknown>)[name];
  const v = Array.isArray(raw) ? raw[0] : raw;
  return v ? String(v).trim() : '';
}

const taskId = computed(
  () =>
    routeParam('taskId') ||
    (route.query.taskId ? String(route.query.taskId).trim() : '') ||
    null
);
const processInstanceId = computed(
  () =>
    routeParam('processInstanceId') ||
    (route.query.processInstanceId ? String(route.query.processInstanceId).trim() : '') ||
    null
);
const formId = computed(() => (route.query.formId ? String(route.query.formId).trim() : null));
const bizPkOverride = computed(() => {
  const q =
    route.query.timeOffId ||
    route.query.leaveId ||
    route.query.dealId ||
    route.query.receiptId ||
    route.query.billId;
  const fromQ = String(q || '').trim();
  return fromQ || null;
});
const isDebug = computed(() => {
  const q = String(route.query.isDebug || '').trim();
  return q === '1' || q.toLowerCase() === 'true';
});
</script>

<template>
  <SailProcessHandle
    :task-id="taskId"
    :process-instance-id="processInstanceId"
    :form-id="formId"
    :biz-pk-override="bizPkOverride"
    :is-debug="isDebug"
  />
</template>
