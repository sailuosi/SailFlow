<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { listTasks, type DemoTaskRow } from '../api/demo';
import { useDemoSession } from '../composables/useDemoSession';
import { formatTime } from '@sail/utils/formatTime';

const router = useRouter();
const { users, userId, ensureUsers, setUserId } = useDemoSession();

const loading = ref(false);
const keyword = ref('');
const total = ref(0);
const pageIndex = ref(1);
const pageSize = ref(20);
const items = ref<DemoTaskRow[]>([]);
const error = ref('');

function titleOf(row: DemoTaskRow) {
  return row.title || row.processName || row.bizChannel || '-';
}

async function load() {
  loading.value = true;
  error.value = '';
  try {
    const res = await listTasks(userId.value, pageIndex.value, pageSize.value);
    let rows = res.items || [];
    if (keyword.value.trim()) {
      const k = keyword.value.trim().toLowerCase();
      rows = rows.filter((r) =>
        [r.title, r.processName, r.activityName, r.bizPK, r.bizChannel]
          .filter(Boolean)
          .some((x) => String(x).toLowerCase().includes(k)),
      );
    }
    items.value = rows;
    total.value = res.total ?? rows.length;
  } catch (e: any) {
    items.value = [];
    total.value = 0;
    error.value = e?.message || String(e);
  } finally {
    loading.value = false;
  }
}

function onUserChange(id: string) {
  setUserId(id);
  pageIndex.value = 1;
  void load();
}

function openHandle(row: DemoTaskRow) {
  router.push({
    path: '/handle',
    query: {
      taskId: row.taskId,
      processInstanceId: row.processInstanceId,
      mode: 'todo',
    },
  });
}

onMounted(async () => {
  await ensureUsers();
  await load();
});
</script>

<template>
  <div>
    <section class="panel">
      <div class="row" style="justify-content: space-between">
        <h2 style="margin: 0">我的待办</h2>
        <div class="row" style="margin: 0">
          <label>当前用户</label>
          <select :value="userId" @change="onUserChange(($event.target as HTMLSelectElement).value)">
            <option v-for="u in users" :key="u.userId" :value="u.userId">
              {{ u.userName }} ({{ u.userId }})
            </option>
          </select>
          <input v-model="keyword" placeholder="标题 / 节点 / 单号" style="min-width: 12rem" @keyup.enter="load" />
          <button class="secondary" type="button" :disabled="loading" @click="load">刷新</button>
          <button type="button" @click="router.push('/start')">发起流程</button>
        </div>
      </div>
      <p v-if="error" class="msg err">{{ error }}</p>
      <el-table v-loading="loading" :data="items" stripe empty-text="暂无待办" style="width: 100%">
        <el-table-column label="操作" width="88" align="center" fixed>
          <template #default="{ row }">
            <el-button type="primary" link @click="openHandle(row)">办理</el-button>
          </template>
        </el-table-column>
        <el-table-column label="标题" min-width="180">
          <template #default="{ row }">{{ titleOf(row) }}</template>
        </el-table-column>
        <el-table-column prop="activityName" label="节点" min-width="120" />
        <el-table-column label="缓急" width="88" align="center">
          <template #default="{ row }">
            <el-tag v-if="Number(row.hurry) > 0" type="danger" size="small" effect="plain">急</el-tag>
            <span v-else class="muted">无</span>
          </template>
        </el-table-column>
        <el-table-column label="办理人" width="120">
          <template #default="{ row }">{{ row.signName || row.signId || '-' }}</template>
        </el-table-column>
        <el-table-column prop="bizPK" label="业务单号" min-width="140" show-overflow-tooltip />
        <el-table-column label="到达时间" width="168">
          <template #default="{ row }">{{ formatTime(row.activeAt || row.createdDateTime) }}</template>
        </el-table-column>
      </el-table>
      <div class="row" style="justify-content: flex-end; margin-top: 0.75rem; margin-bottom: 0">
        <span class="muted">共 {{ total }} 条</span>
        <button
          class="secondary"
          type="button"
          :disabled="pageIndex <= 1 || loading"
          @click="pageIndex--; load()"
        >
          上一页
        </button>
        <span>第 {{ pageIndex }} 页</span>
        <button
          class="secondary"
          type="button"
          :disabled="items.length < pageSize || loading"
          @click="pageIndex++; load()"
        >
          下一页
        </button>
      </div>
    </section>
  </div>
</template>

<style scoped>
.muted { color: #9ca3af; font-size: 0.9rem; }
</style>
