<script setup lang="ts">
import { computed, ref } from 'vue';
import { useRouter } from 'vue-router';
import { createTimeOff, fetchUsers } from '../api/oa';
import { useSession } from '../composables/useSession';
import { onMounted } from 'vue';

const router = useRouter();
const { user } = useSession();

const leaveKind = ref(2);
const excuse = ref('');
const beginAt = ref('');
const finishAt = ref('');
const assigneeUserId = ref('demo-bob');
const users = ref<{ userId: string; userName: string }[]>([]);
const error = ref('');
const loading = ref(false);

const spanDays = computed(() => {
  if (!beginAt.value || !finishAt.value) return 0;
  const a = new Date(beginAt.value);
  const b = new Date(finishAt.value);
  if (b < a) return 0;
  return Math.floor((b.getTime() - a.getTime()) / 86400000) + 1;
});

onMounted(async () => {
  const today = new Date().toISOString().slice(0, 10);
  beginAt.value = today;
  finishAt.value = today;
  const res = await fetchUsers();
  users.value = res.items || [];
  const other = users.value.find((u) => u.userId !== user.value?.userId);
  if (other) assigneeUserId.value = other.userId;
});

async function submit() {
  loading.value = true;
  error.value = '';
  try {
    const assignee = users.value.find((u) => u.userId === assigneeUserId.value);
    const res = await createTimeOff({
      leaveKind: leaveKind.value,
      excuse: excuse.value,
      beginAt: beginAt.value ? `${beginAt.value}T09:00:00` : null,
      finishAt: finishAt.value ? `${finishAt.value}T18:00:00` : null,
      spanDays: spanDays.value,
      assigneeUserId: assigneeUserId.value,
      assigneeUserName: assignee?.userName,
    });
    if (!res.ok) throw new Error(res.message || 'create failed');
    await router.push({ path: '/oa/timeoff/detail', query: { id: res.bizPK } });
  } catch (e: any) {
    error.value = e?.message || String(e);
  } finally {
    loading.value = false;
  }
}
</script>

<template>
  <section class="panel">
    <h2>请假申请</h2>
    <p class="muted">创建即启流；审批人请选另一位演示用户，便于切换账号办理。</p>
    <div class="form">
      <label>类型</label>
      <select v-model.number="leaveKind">
        <option :value="1">病假</option>
        <option :value="2">事假</option>
        <option :value="3">婚假</option>
      </select>
      <label>开始日期</label>
      <input v-model="beginAt" type="date" />
      <label>结束日期</label>
      <input v-model="finishAt" type="date" />
      <label>折合天数</label>
      <input :value="spanDays" readonly />
      <label>事由</label>
      <textarea v-model="excuse" rows="3" />
      <label>审批人</label>
      <select v-model="assigneeUserId">
        <option v-for="u in users" :key="u.userId" :value="u.userId">
          {{ u.userName }} ({{ u.userId }})
        </option>
      </select>
      <button type="button" :disabled="loading" @click="submit">
        {{ loading ? '提交中…' : '提交并启流' }}
      </button>
      <p v-if="error" class="err">{{ error }}</p>
    </div>
  </section>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1.25rem; max-width: 560px; }
.form { display: grid; gap: 0.45rem; }
label { font-size: 0.85rem; color: #64748b; margin-top: 0.35rem; }
input, select, textarea, button {
  font: inherit; padding: 0.45rem 0.65rem; border-radius: 8px; border: 1px solid #cbd5e1;
}
button { background: #2563eb; color: #fff; border-color: #2563eb; cursor: pointer; margin-top: 0.75rem; }
.muted { color: #64748b; font-size: 0.9rem; }
.err { color: #b91c1c; }
</style>
