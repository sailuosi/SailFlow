<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { listMyInstances } from '../api/oa';
import { useSession } from '../composables/useSession';

const { user } = useSession();
const items = ref<any[]>([]);
const error = ref('');

const stateLabel: Record<number, string> = {
  1: '运行中',
  2: '完成',
  3: '挂起',
  4: '取消',
  5: '终止',
};

onMounted(async () => {
  if (!user.value?.userId) return;
  try {
    const res = await listMyInstances(user.value.userId);
    items.value = res.items || [];
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
});
</script>

<template>
  <section class="panel">
    <h2>我的流程</h2>
    <p class="muted">当前用户作为发起人的流程实例。</p>
    <p v-if="error" class="err">{{ error }}</p>
    <table>
      <thead>
        <tr><th>标题</th><th>流程</th><th>业务</th><th>状态</th><th>发起时间</th></tr>
      </thead>
      <tbody>
        <tr v-for="row in items" :key="row.processInstanceId">
          <td>{{ row.title || '-' }}</td>
          <td>{{ row.processName }}</td>
          <td>{{ row.bizChannel }} / {{ row.bizPK }}</td>
          <td>{{ stateLabel[row.processState] ?? row.processState }}</td>
          <td>{{ row.createdDateTime }}</td>
        </tr>
      </tbody>
    </table>
    <p v-if="!items.length && !error" class="muted">暂无</p>
  </section>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1rem; }
table { width: 100%; border-collapse: collapse; margin-top: 0.75rem; }
th, td { border-bottom: 1px solid #e5e7eb; padding: 0.5rem; text-align: left; font-size: 0.92rem; }
.muted { color: #64748b; } .err { color: #b91c1c; }
</style>
