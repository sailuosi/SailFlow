<script setup lang="ts">
import { ref } from 'vue';
import { useSession } from '../composables/useSession';

const msg = ref('');
const err = ref('');
const { headers } = useSession();

async function boot() {
  msg.value = '';
  err.value = '';
  try {
    const res = await fetch('/api/oa/wf/bootstrap', { method: 'POST', headers: headers() });
    const data = await res.json();
    if (!data.ok) throw new Error(data.message || 'bootstrap failed');
    msg.value = `已导入：请假 / 合同 / 回款 / ERP单据`;
  } catch (e: any) {
    err.value = e?.message || String(e);
  }
}
</script>

<template>
  <section class="panel">
    <h2>OA 示例宿主</h2>
    <p>范围已锁定：工作流 + CRM + ERP。当前 <strong>W0–W3</strong> 可演示。</p>
    <ul>
      <li>请假：创建即启流</li>
      <li>CRM：漏斗 CRUD；合同/回款草稿再提交</li>
      <li>ERP：主数据 + 12 类单据草稿再提交（共用审批）</li>
    </ul>
    <div class="row">
      <button type="button" @click="boot">重新导入种子 BPMN</button>
      <RouterLink class="btn" to="/oa/timeoff/create">去请假</RouterLink>
      <RouterLink class="btn" to="/crm/deal">合同</RouterLink>
      <RouterLink class="btn" to="/erp/po">采购订单</RouterLink>
      <RouterLink class="btn secondary" to="/wf/todo">我的待办</RouterLink>
    </div>
    <p v-if="msg" class="ok">{{ msg }}</p>
    <p v-if="err" class="err">{{ err }}</p>
  </section>
</template>

<style scoped>
.panel {
  background: #fff;
  border: 1px solid #e5e7eb;
  border-radius: 12px;
  padding: 1.25rem;
}
.row { display: flex; gap: 0.75rem; flex-wrap: wrap; margin-top: 1rem; }
button, .btn {
  font: inherit;
  padding: 0.45rem 0.85rem;
  border-radius: 8px;
  border: 1px solid #2563eb;
  background: #2563eb;
  color: #fff;
  cursor: pointer;
  display: inline-block;
}
.btn.secondary { background: #fff; color: #111827; border-color: #cbd5e1; }
.ok { color: #047857; }
.err { color: #b91c1c; }
</style>
