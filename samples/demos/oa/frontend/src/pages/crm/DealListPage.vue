<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { docStatusLabel, listDeals, saveDeal, submitDeal } from '../../api/crm';
import { fetchUsers } from '../../api/oa';
import { useSession } from '../../composables/useSession';

const router = useRouter();
const { user } = useSession();
const items = ref<any[]>([]);
const users = ref<{ userId: string; userName: string }[]>([]);
const assigneeUserId = ref('demo-bob');
const form = ref({ dealName: '', accountName: '', amount: 10000, remark: '' });
const error = ref('');

async function load() {
  const res = await listDeals(user.value?.userId);
  items.value = res.items || [];
}

async function createDraft() {
  error.value = '';
  try {
    const res = await saveDeal({ ...form.value });
    await load();
    await router.push({ path: '/crm/deal/edit', query: { id: res.item.dealId } });
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

async function submit(row: any) {
  error.value = '';
  try {
    const assignee = users.value.find((u) => u.userId === assigneeUserId.value);
    await submitDeal({
      dealId: row.dealId,
      assigneeUserId: assigneeUserId.value,
      assigneeUserName: assignee?.userName,
    });
    await load();
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

onMounted(async () => {
  const u = await fetchUsers();
  users.value = u.items || [];
  const other = users.value.find((x) => x.userId !== user.value?.userId);
  if (other) assigneeUserId.value = other.userId;
  await load();
});
</script>

<template>
  <section class="panel">
    <h2>合同</h2>
    <p class="muted">先保存草稿，再提交启流（审批人选右侧用户）。</p>
    <div class="form">
      <input v-model="form.dealName" placeholder="合同名称" />
      <input v-model="form.accountName" placeholder="客户名称" />
      <input v-model.number="form.amount" type="number" placeholder="金额" />
      <input v-model="form.remark" placeholder="备注" />
      <button type="button" @click="createDraft">新建草稿</button>
    </div>
    <div class="row">
      <label>提交时审批人</label>
      <select v-model="assigneeUserId">
        <option v-for="u in users" :key="u.userId" :value="u.userId">{{ u.userName }}</option>
      </select>
    </div>
    <p v-if="error" class="err">{{ error }}</p>
    <table>
      <thead>
        <tr><th>编号</th><th>名称</th><th>客户</th><th>金额</th><th>状态</th><th></th></tr>
      </thead>
      <tbody>
        <tr v-for="row in items" :key="row.dealId">
          <td>{{ row.dealNo }}</td>
          <td>{{ row.dealName }}</td>
          <td>{{ row.accountName }}</td>
          <td>{{ row.amount }}</td>
          <td>{{ docStatusLabel[row.docStatus] ?? row.docStatus }}</td>
          <td class="acts">
            <button type="button" class="link" @click="router.push({ path: '/crm/deal/edit', query: { id: row.dealId } })">打开</button>
            <button
              v-if="row.docStatus === 0 || row.docStatus === 30"
              type="button"
              class="link"
              @click="submit(row)"
            >提交审批</button>
          </td>
        </tr>
      </tbody>
    </table>
  </section>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1rem; }
.form, .row { display: flex; flex-wrap: wrap; gap: 0.5rem; margin-bottom: 0.75rem; align-items: center; }
input, select, button { font: inherit; padding: 0.4rem 0.65rem; border-radius: 8px; border: 1px solid #cbd5e1; }
button { background: #2563eb; color: #fff; border-color: #2563eb; cursor: pointer; }
table { width: 100%; border-collapse: collapse; font-size: 0.92rem; }
th, td { border-bottom: 1px solid #e5e7eb; padding: 0.45rem; text-align: left; }
.link { background: transparent; color: #2563eb; border: 0; cursor: pointer; padding: 0 0.35rem; }
.acts { white-space: nowrap; }
.muted { color: #64748b; } .err { color: #b91c1c; }
</style>
