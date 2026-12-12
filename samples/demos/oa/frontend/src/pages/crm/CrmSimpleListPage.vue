<script setup lang="ts">
import { onMounted, ref } from 'vue';

const props = defineProps<{
  title: string;
  load: () => Promise<{ items: any[] }>;
  save: (body: Record<string, unknown>) => Promise<any>;
  fields: { key: string; label: string; type?: string }[];
  nameKey: string;
}>();

const items = ref<any[]>([]);
const form = ref<Record<string, unknown>>({});
const error = ref('');
const msg = ref('');

async function refresh() {
  const res = await props.load();
  items.value = res.items || [];
}

async function onSave() {
  error.value = '';
  msg.value = '';
  try {
    await props.save({ ...form.value });
    form.value = {};
    msg.value = '已保存';
    await refresh();
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
}

onMounted(refresh);
</script>

<template>
  <section class="panel">
    <h2>{{ title }}</h2>
    <div class="form">
      <template v-for="f in fields" :key="f.key">
        <label>{{ f.label }}</label>
        <input v-model="form[f.key]" :type="f.type || 'text'" />
      </template>
      <button type="button" @click="onSave">新增</button>
    </div>
    <p v-if="msg" class="ok">{{ msg }}</p>
    <p v-if="error" class="err">{{ error }}</p>
    <table>
      <thead>
        <tr>
          <th v-for="f in fields" :key="f.key">{{ f.label }}</th>
          <th>负责人</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="(row, i) in items" :key="i">
          <td v-for="f in fields" :key="f.key">{{ row[f.key] }}</td>
          <td>{{ row.ownerName || row.ownerId }}</td>
        </tr>
      </tbody>
    </table>
  </section>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1rem; }
.form { display: grid; grid-template-columns: 100px 1fr; gap: 0.35rem 0.75rem; max-width: 520px; margin-bottom: 1rem; }
button { grid-column: 2; justify-self: start; background: #2563eb; color: #fff; border: 0; border-radius: 8px; padding: 0.4rem 0.8rem; cursor: pointer; }
input { font: inherit; padding: 0.35rem 0.5rem; border: 1px solid #cbd5e1; border-radius: 6px; }
table { width: 100%; border-collapse: collapse; font-size: 0.92rem; }
th, td { border-bottom: 1px solid #e5e7eb; padding: 0.45rem; text-align: left; }
.ok { color: #047857; } .err { color: #b91c1c; }
</style>
