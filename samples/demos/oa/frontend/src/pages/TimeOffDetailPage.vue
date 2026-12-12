<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRoute } from 'vue-router';
import { getTimeOff, type TimeOffRow } from '../api/oa';

const route = useRoute();
const item = ref<TimeOffRow | null>(null);
const error = ref('');

const kindLabel: Record<number, string> = { 1: '病假', 2: '事假', 3: '婚假' };
const statusLabel: Record<number, string> = {
  10: '审批中',
  20: '已通过',
  30: '已驳回',
  40: '已撤销',
};

onMounted(async () => {
  const id = String(route.query.id || '');
  if (!id) {
    error.value = '缺少 id';
    return;
  }
  try {
    const res = await getTimeOff(id);
    item.value = res.item;
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
});
</script>

<template>
  <section class="panel">
    <h2>请假详情</h2>
    <p v-if="error" class="err">{{ error }}</p>
    <dl v-if="item">
      <dt>状态</dt><dd>{{ statusLabel[item.docStatus ?? 0] || item.docStatus }}</dd>
      <dt>申请人</dt><dd>{{ item.applicantName }} ({{ item.applicantId }})</dd>
      <dt>类型</dt><dd>{{ kindLabel[item.leaveKind ?? 0] || item.leaveKind }}</dd>
      <dt>天数</dt><dd>{{ item.spanDays }}</dd>
      <dt>起止</dt><dd>{{ item.beginAt }} ~ {{ item.finishAt }}</dd>
      <dt>事由</dt><dd>{{ item.excuse }}</dd>
      <dt>流程实例</dt><dd>{{ item.procInstId || '-' }}</dd>
    </dl>
  </section>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1.25rem; max-width: 640px; }
dl { display: grid; grid-template-columns: 120px 1fr; gap: 0.5rem 0.75rem; }
dt { color: #64748b; }
.err { color: #b91c1c; }
</style>
