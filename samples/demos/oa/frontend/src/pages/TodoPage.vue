<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { listTodo, type TaskRow } from '../api/oa';
import { useSession } from '../composables/useSession';

const router = useRouter();
const { user } = useSession();
const items = ref<TaskRow[]>([]);
const error = ref('');

async function load() {
  if (!user.value?.userId) return;
  try {
    const res = await listTodo(user.value.userId);
    items.value = res.items || [];
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

onMounted(load);
</script>

<template>
  <section class="panel">
    <h2>我的待办</h2>
    <p class="muted">当前用户：{{ user?.userName }}。请假提交时若指定了审批人，请切换该账号登录后办理。</p>
    <p v-if="error" class="err">{{ error }}</p>
    <table>
      <thead>
        <tr><th>标题</th><th>节点</th><th>业务</th><th></th></tr>
      </thead>
      <tbody>
        <tr v-for="row in items" :key="row.taskId">
          <td>{{ row.title || row.processName || '-' }}</td>
          <td>{{ row.activityName }}</td>
          <td>{{ row.bizChannel }} / {{ row.bizPK }}</td>
          <td>
            <button type="button" class="link" @click="router.push({ path: '/wf/handle', query: { taskId: row.taskId } })">
              办理
            </button>
          </td>
        </tr>
      </tbody>
    </table>
    <p v-if="!items.length && !error" class="muted">暂无待办</p>
  </section>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1rem; }
table { width: 100%; border-collapse: collapse; margin-top: 0.75rem; }
th, td { border-bottom: 1px solid #e5e7eb; padding: 0.5rem; text-align: left; font-size: 0.92rem; }
.link { border: 0; background: transparent; color: #2563eb; cursor: pointer; font: inherit; }
.muted { color: #64748b; }
.err { color: #b91c1c; }
</style>
