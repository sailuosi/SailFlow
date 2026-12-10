<script setup lang="ts">
import { onMounted, ref } from 'vue';
import {
  ensureSchema,
  importFixture,
  listTasks,
  listUsers,
  runTask,
  startProcess,
  type DemoUser,
} from '../api/demo';

const users = ref<DemoUser[]>([]);
const userId = ref('demo-alice');
const processId = ref('b1e0e001-5eed-4000-8000-0000000000d1');
const version = ref('1');
const message = ref('');
const error = ref('');
const tasks = ref<any[]>([]);

async function refreshTasks() {
  const res = await listTasks(userId.value);
  tasks.value = res.items || [];
}

async function onEnsure() {
  error.value = '';
  const res = await ensureSchema();
  message.value = `schema ok, seeded=${res.seeded}`;
}

async function onImport() {
  error.value = '';
  try {
    const res = await importFixture();
    processId.value = res.processId;
    version.value = res.version;
    message.value = `imported ${res.processId} / ${res.version}`;
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

async function onStart() {
  error.value = '';
  try {
    const user = users.value.find((u) => u.userId === userId.value) || {
      userId: userId.value,
      userName: userId.value,
    };
    const res = await startProcess({
      processId: processId.value,
      version: version.value,
      userId: user.userId,
      userName: user.userName,
      assigneeUserId: user.userId,
      assigneeUserName: user.userName,
    });
    message.value = res.ok
      ? `started pi=${res.processInstanceId}`
      : `start failed: ${res.status} ${res.message || ''}`;
    await refreshTasks();
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

async function onRun(taskId: string) {
  error.value = '';
  try {
    const user = users.value.find((u) => u.userId === userId.value);
    const res = await runTask({
      taskId,
      userId: userId.value,
      userName: user?.userName,
    });
    message.value = res.ok ? `run ok` : `run failed: ${res.status} ${res.message || ''}`;
    await refreshTasks();
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

onMounted(async () => {
  users.value = (await listUsers()).items;
  await refreshTasks();
});
</script>

<template>
  <div>
    <section class="panel">
      <h2>启用链路</h2>
      <div class="row">
        <label>当前用户</label>
        <select v-model="userId" @change="refreshTasks">
          <option v-for="u in users" :key="u.userId" :value="u.userId">
            {{ u.userName }} ({{ u.userId }})
          </option>
        </select>
        <button class="secondary" type="button" @click="onEnsure">Ensure Schema</button>
        <button class="secondary" type="button" @click="onImport">Import fixture</button>
      </div>
      <div class="row">
        <label>ProcessId</label>
        <input v-model="processId" style="min-width: 18rem" />
        <label>Version</label>
        <input v-model="version" style="width: 4rem" />
        <button type="button" @click="onStart">Start</button>
        <button class="secondary" type="button" @click="refreshTasks">Refresh tasks</button>
      </div>
      <p class="msg">{{ message }}</p>
      <p v-if="error" class="msg err">{{ error }}</p>
    </section>

    <section class="panel">
      <h2>待办</h2>
      <table v-if="tasks.length" width="100%" cellspacing="0">
        <thead>
          <tr>
            <th align="left">Activity</th>
            <th align="left">TaskId</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="t in tasks" :key="t.taskId">
            <td>{{ t.activityName || t.activityId }}</td>
            <td><code>{{ t.taskId }}</code></td>
            <td><button type="button" @click="onRun(t.taskId)">同意</button></td>
          </tr>
        </tbody>
      </table>
      <p v-else class="msg">暂无待办</p>
    </section>
  </div>
</template>
