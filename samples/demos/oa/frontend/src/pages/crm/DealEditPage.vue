<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { docStatusLabel, getDeal, saveDeal, submitDeal } from '../../api/crm';
import { fetchUsers } from '../../api/oa';
import { useSession } from '../../composables/useSession';

const route = useRoute();
const router = useRouter();
const { user } = useSession();
const item = ref<any>(null);
const users = ref<{ userId: string; userName: string }[]>([]);
const assigneeUserId = ref('demo-bob');
const error = ref('');

onMounted(async () => {
  const id = String(route.query.id || '');
  const u = await fetchUsers();
  users.value = u.items || [];
  const other = users.value.find((x) => x.userId !== user.value?.userId);
  if (other) assigneeUserId.value = other.userId;
  if (!id) return;
  const res = await getDeal(id);
  item.value = res.item;
});

async function save() {
  if (!item.value) return;
  error.value = '';
  try {
    const res = await saveDeal(item.value);
    item.value = res.item;
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

async function submit() {
  if (!item.value) return;
  error.value = '';
  try {
    await save();
    const assignee = users.value.find((u) => u.userId === assigneeUserId.value);
    await submitDeal({
      dealId: item.value.dealId,
      assigneeUserId: assigneeUserId.value,
      assigneeUserName: assignee?.userName,
    });
    await router.push('/crm/deal');
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}
</script>

<template>
  <section class="panel" v-if="item">
    <h2>合同 · {{ docStatusLabel[item.docStatus] ?? item.docStatus }}</h2>
    <div class="form">
      <label>名称</label><input v-model="item.dealName" :disabled="item.docStatus === 10 || item.docStatus === 20" />
      <label>客户</label><input v-model="item.accountName" :disabled="item.docStatus === 10 || item.docStatus === 20" />
      <label>金额</label><input v-model.number="item.amount" type="number" :disabled="item.docStatus === 10 || item.docStatus === 20" />
      <label>备注</label><textarea v-model="item.remark" :disabled="item.docStatus === 10 || item.docStatus === 20" />
      <label>审批人</label>
      <select v-model="assigneeUserId" :disabled="item.docStatus === 10 || item.docStatus === 20">
        <option v-for="u in users" :key="u.userId" :value="u.userId">{{ u.userName }}</option>
      </select>
    </div>
    <div class="row" v-if="item.docStatus === 0 || item.docStatus === 30">
      <button type="button" @click="save">保存草稿</button>
      <button type="button" @click="submit">提交审批</button>
    </div>
    <p v-if="error" class="err">{{ error }}</p>
  </section>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1.25rem; max-width: 560px; }
.form { display: grid; grid-template-columns: 80px 1fr; gap: 0.45rem 0.75rem; }
.row { display: flex; gap: 0.75rem; margin-top: 1rem; }
input, textarea, select, button { font: inherit; padding: 0.4rem 0.65rem; border-radius: 8px; border: 1px solid #cbd5e1; }
button { background: #2563eb; color: #fff; border-color: #2563eb; cursor: pointer; }
.err { color: #b91c1c; }
</style>
