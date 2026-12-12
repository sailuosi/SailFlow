<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { listCopyto } from '../api/oa';
import { useSession } from '../composables/useSession';

const router = useRouter();
const { user } = useSession();
const items = ref<any[]>([]);
const error = ref('');

onMounted(async () => {
  if (!user.value?.userId) return;
  try {
    const res = await listCopyto(user.value.userId);
    items.value = res.items || [];
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
});
</script>

<template>
  <section class="panel">
    <h2>抄送我的</h2>
    <p class="muted">知会箱：不产生待办、不能审批推进。可只读打开关联任务。</p>
    <p v-if="error" class="err">{{ error }}</p>
    <table>
      <thead>
        <tr><th>流程</th><th>节点</th><th>业务</th><th>抄送人</th><th>原因</th><th></th></tr>
      </thead>
      <tbody>
        <tr v-for="row in items" :key="row.processCopytoId">
          <td>{{ row.processName }}</td>
          <td>{{ row.taskName }}</td>
          <td>{{ row.bizPK }}</td>
          <td>{{ row.creatorName }}</td>
          <td>{{ row.reason }}</td>
          <td>
            <button
              v-if="row.taskId"
              type="button"
              class="link"
              @click="router.push({ path: '/wf/handle', query: { taskId: row.taskId, mode: 'done' } })"
            >查看</button>
          </td>
        </tr>
      </tbody>
    </table>
    <p v-if="!items.length && !error" class="muted">暂无抄送</p>
  </section>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1rem; }
table { width: 100%; border-collapse: collapse; margin-top: 0.75rem; }
th, td { border-bottom: 1px solid #e5e7eb; padding: 0.5rem; text-align: left; font-size: 0.92rem; }
.link { border: 0; background: transparent; color: #2563eb; cursor: pointer; font: inherit; }
.muted { color: #64748b; } .err { color: #b91c1c; }
</style>
