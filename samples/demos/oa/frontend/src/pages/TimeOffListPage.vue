<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { listTimeOff, type TimeOffRow } from '../api/oa';
import { useSession } from '../composables/useSession';

const router = useRouter();
const { user } = useSession();
const items = ref<TimeOffRow[]>([]);
const error = ref('');

const kindLabel: Record<number, string> = { 1: '病假', 2: '事假', 3: '婚假' };
const statusLabel: Record<number, string> = {
  10: '审批中',
  20: '已通过',
  30: '已驳回',
  40: '已撤销',
};

async function load() {
  error.value = '';
  try {
    const res = await listTimeOff(user.value?.userId);
    items.value = res.items || [];
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

onMounted(load);
</script>

<template>
  <section class="panel">
    <div class="row">
      <h2>我的请假</h2>
      <RouterLink class="btn" to="/oa/timeoff/create">新建</RouterLink>
    </div>
    <p v-if="error" class="err">{{ error }}</p>
    <table>
      <thead>
        <tr>
          <th>状态</th>
          <th>类型</th>
          <th>天数</th>
          <th>起止</th>
          <th>事由</th>
          <th></th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="row in items" :key="row.toffId">
          <td>{{ statusLabel[row.docStatus ?? 0] || row.docStatus }}</td>
          <td>{{ kindLabel[row.leaveKind ?? 0] || row.leaveKind }}</td>
          <td>{{ row.spanDays }}</td>
          <td>{{ (row.beginAt || '').slice(0, 10) }} ~ {{ (row.finishAt || '').slice(0, 10) }}</td>
          <td>{{ row.excuse }}</td>
          <td>
            <button type="button" class="link" @click="router.push({ path: '/oa/timeoff/detail', query: { id: row.toffId } })">
              详情
            </button>
          </td>
        </tr>
      </tbody>
    </table>
    <p v-if="!items.length && !error" class="muted">暂无记录</p>
  </section>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1rem; }
.row { display: flex; justify-content: space-between; align-items: center; }
table { width: 100%; border-collapse: collapse; margin-top: 0.75rem; font-size: 0.92rem; }
th, td { border-bottom: 1px solid #e5e7eb; padding: 0.5rem; text-align: left; }
.btn {
  background: #2563eb; color: #fff; border-radius: 8px; padding: 0.35rem 0.75rem;
  border: 1px solid #2563eb;
}
.link { border: 0; background: transparent; color: #2563eb; cursor: pointer; font: inherit; }
.err { color: #b91c1c; }
.muted { color: #94a3b8; }
</style>
