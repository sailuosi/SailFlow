<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { docStatusLabel, listDeals, listReceipts, saveReceipt, submitReceipt } from '../../api/crm';
import { fetchUsers } from '../../api/oa';
import { useSession } from '../../composables/useSession';

const router = useRouter();
const { user } = useSession();
const items = ref<any[]>([]);
const deals = ref<any[]>([]);
const users = ref<{ userId: string; userName: string }[]>([]);
const assigneeUserId = ref('demo-bob');
const form = ref({ dealId: '', amount: 1000, payWay: 2, remark: '' });
const error = ref('');

async function load() {
  const [r, d] = await Promise.all([
    listReceipts(user.value?.userId),
    listDeals(user.value?.userId),
  ]);
  items.value = r.items || [];
  deals.value = (d.items || []).filter((x: any) => x.docStatus === 20);
  if (!form.value.dealId && deals.value.length) form.value.dealId = deals.value[0].dealId;
}

async function createDraft() {
  error.value = '';
  try {
    if (!form.value.dealId) throw new Error('请选择已通过的合同');
    const res = await saveReceipt({
      dealId: form.value.dealId,
      amount: form.value.amount,
      payWay: form.value.payWay,
      remark: form.value.remark,
    });
    await load();
    await router.push({ path: '/crm/receipt/edit', query: { id: res.item.receiptId } });
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

async function submit(row: any) {
  error.value = '';
  try {
    const assignee = users.value.find((u) => u.userId === assigneeUserId.value);
    await submitReceipt({
      receiptId: row.receiptId,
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
    <h2>回款</h2>
    <p class="muted">需关联<strong>已通过</strong>的合同；草稿保存后再提交审批。</p>
    <div class="form">
      <select v-model="form.dealId">
        <option value="" disabled>选择已通过合同</option>
        <option v-for="d in deals" :key="d.dealId" :value="d.dealId">
          {{ d.dealNo }} · {{ d.dealName }} ({{ d.amount }})
        </option>
      </select>
      <input v-model.number="form.amount" type="number" placeholder="回款金额" />
      <select v-model.number="form.payWay">
        <option :value="1">现金</option>
        <option :value="2">转账</option>
        <option :value="3">支票</option>
        <option :value="4">其它</option>
      </select>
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
        <tr><th>编号</th><th>合同</th><th>金额</th><th>状态</th><th></th></tr>
      </thead>
      <tbody>
        <tr v-for="row in items" :key="row.receiptId">
          <td>{{ row.receiptNo }}</td>
          <td>{{ row.dealName }}</td>
          <td>{{ row.amount }}</td>
          <td>{{ docStatusLabel[row.docStatus] ?? row.docStatus }}</td>
          <td>
            <button type="button" class="link" @click="router.push({ path: '/crm/receipt/edit', query: { id: row.receiptId } })">打开</button>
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
.link { background: transparent; color: #2563eb; border: 0; cursor: pointer; }
.muted { color: #64748b; } .err { color: #b91c1c; }
</style>
