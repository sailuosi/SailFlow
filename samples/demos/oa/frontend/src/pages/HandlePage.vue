<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import {
  approveTask,
  createCopyto,
  fetchUsers,
  getTask,
  rejectTask,
  type TimeOffRow,
} from '../api/oa';
import { useSession } from '../composables/useSession';

const route = useRoute();
const router = useRouter();
const { user } = useSession();
const canHandle = ref(false);
const biz = ref<any>(null);
const taskTitle = ref('');
const comment = ref('');
const error = ref('');
const message = ref('');
const loading = ref(false);
const users = ref<{ userId: string; userName: string }[]>([]);
const copytoUserId = ref('demo-carol');
const copytoReason = ref('请知悉');

const kindLabel: Record<number, string> = { 1: '病假', 2: '事假', 3: '婚假' };
const modeDone = computed(() => route.query.mode === 'done');

async function load() {
  const taskId = String(route.query.taskId || '');
  if (!taskId) {
    error.value = '缺少 taskId';
    return;
  }
  const res = await getTask(taskId);
  canHandle.value = !!res.canHandle && !modeDone.value;
  biz.value = res.biz || null;
  taskTitle.value = res.task?.title || res.task?.processName || res.task?.activityName || taskId;
}

async function run(verb: 'approve' | 'reject') {
  loading.value = true;
  error.value = '';
  message.value = '';
  try {
    const taskId = String(route.query.taskId || '');
    const res = verb === 'approve'
      ? await approveTask(taskId, comment.value)
      : await rejectTask(taskId, comment.value);
    if (!res.ok) throw new Error(res.message || 'failed');
    message.value = verb === 'approve' ? '已通过' : '已驳回';
    await router.push('/wf/todo');
  } catch (e: any) {
    error.value = e?.message || String(e);
  } finally {
    loading.value = false;
  }
}

async function doCopyto() {
  loading.value = true;
  error.value = '';
  message.value = '';
  try {
    const taskId = String(route.query.taskId || '');
    const target = users.value.find((u) => u.userId === copytoUserId.value);
    await createCopyto({
      taskId,
      reason: copytoReason.value,
      targets: [{ userId: copytoUserId.value, userName: target?.userName }],
    });
    message.value = `已抄送 ${target?.userName || copytoUserId.value}`;
  } catch (e: any) {
    error.value = e?.message || String(e);
  } finally {
    loading.value = false;
  }
}

onMounted(async () => {
  try {
    const u = await fetchUsers();
    users.value = (u.items || []).filter((x) => x.userId !== user.value?.userId);
    if (users.value.length) copytoUserId.value = users.value[0].userId;
    await load();
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
});
</script>

<template>
  <section class="panel">
    <h2>办理 · {{ taskTitle }}</h2>
    <div v-if="biz" class="biz">
      <template v-if="biz.excuse != null || biz.leaveKind != null">
        <h3>请假单</h3>
        <p>类型：{{ kindLabel[biz.leaveKind ?? 0] || biz.leaveKind }} · 天数 {{ biz.spanDays }}</p>
        <p>起止：{{ biz.beginAt }} ~ {{ biz.finishAt }}</p>
        <p>事由：{{ biz.excuse }}</p>
        <p>申请人：{{ biz.applicantName }}</p>
      </template>
      <template v-else-if="biz.dealName != null && biz.dealNo != null">
        <h3>合同</h3>
        <p>{{ biz.dealNo }} · {{ biz.dealName }}</p>
        <p>客户：{{ biz.accountName }} · 金额 {{ biz.amount }}</p>
        <p>备注：{{ biz.remark }}</p>
      </template>
      <template v-else-if="biz.receiptNo != null">
        <h3>回款</h3>
        <p>{{ biz.receiptNo }} · 合同 {{ biz.dealName }}</p>
        <p>金额 {{ biz.amount }} · {{ biz.accountName }}</p>
        <p>备注：{{ biz.remark }}</p>
      </template>
      <template v-else-if="biz.billKind != null || biz.billNo != null">
        <h3>ERP · {{ biz.billKind }}</h3>
        <p>{{ biz.billNo }} · {{ biz.title }}</p>
        <p>往来：{{ biz.partnerName }} · 仓 {{ biz.whName }}</p>
        <p>金额 {{ biz.amount }} · 数量 {{ biz.qty }}</p>
        <p>备注：{{ biz.remark }}</p>
      </template>
      <pre v-else>{{ biz }}</pre>
    </div>
    <div v-if="canHandle" class="actions">
      <label>意见</label>
      <textarea v-model="comment" rows="2" />
      <div class="row">
        <button type="button" :disabled="loading" @click="run('approve')">同意</button>
        <button type="button" class="danger" :disabled="loading" @click="run('reject')">驳回</button>
      </div>
      <div class="copyto">
        <label>抄送（不产生待办）</label>
        <div class="row">
          <select v-model="copytoUserId">
            <option v-for="u in users" :key="u.userId" :value="u.userId">{{ u.userName }}</option>
          </select>
          <input v-model="copytoReason" placeholder="原因" />
          <button type="button" class="secondary" :disabled="loading" @click="doCopyto">抄送</button>
        </div>
      </div>
    </div>
    <p v-else class="muted">只读查看</p>
    <p v-if="error" class="err">{{ error }}</p>
    <p v-if="message" class="ok">{{ message }}</p>
  </section>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1.25rem; max-width: 720px; }
.biz { background: #f8fafc; border-radius: 8px; padding: 0.75rem 1rem; margin: 1rem 0; }
.actions { display: grid; gap: 0.5rem; }
.copyto { margin-top: 0.5rem; padding-top: 0.75rem; border-top: 1px dashed #e2e8f0; }
textarea, input, select, button {
  font: inherit; padding: 0.45rem 0.65rem; border-radius: 8px; border: 1px solid #cbd5e1;
}
.row { display: flex; gap: 0.75rem; flex-wrap: wrap; align-items: center; }
button { background: #2563eb; color: #fff; border-color: #2563eb; cursor: pointer; }
button.danger { background: #b91c1c; border-color: #b91c1c; }
button.secondary { background: #fff; color: #111827; border-color: #cbd5e1; }
.err { color: #b91c1c; }
.ok { color: #047857; }
.muted { color: #64748b; }
</style>
