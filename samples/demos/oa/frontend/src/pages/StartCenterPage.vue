<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { listLaunchers } from '../api/oa';

const router = useRouter();
const items = ref<{ key: string; title: string; path: string; mode: string }[]>([]);
const error = ref('');

const modeLabel: Record<string, string> = {
  'create-start': '创建即启流',
  'draft-submit': '草稿再提交',
  hub: '入口',
};

onMounted(async () => {
  try {
    const res = await listLaunchers();
    items.value = res.items || [];
  } catch (e: any) {
    error.value = e?.message || String(e);
  }
});
</script>

<template>
  <section class="panel">
    <h2>发起中心</h2>
    <p class="muted">从这里跳到各业务表单；审批中心不直接启流。</p>
    <p v-if="error" class="err">{{ error }}</p>
    <ul>
      <li v-for="row in items" :key="row.key">
        <button type="button" class="link" @click="router.push(row.path)">{{ row.title }}</button>
        <span class="tag">{{ modeLabel[row.mode] || row.mode }}</span>
      </li>
    </ul>
  </section>
</template>

<style scoped>
.panel { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 1.25rem; }
ul { list-style: none; padding: 0; margin: 0.75rem 0 0; }
li { display: flex; align-items: center; gap: 0.75rem; padding: 0.55rem 0; border-bottom: 1px solid #f1f5f9; }
.link { border: 0; background: transparent; color: #2563eb; cursor: pointer; font: inherit; font-size: 1rem; }
.tag { font-size: 0.75rem; color: #64748b; background: #f1f5f9; padding: 0.15rem 0.45rem; border-radius: 999px; }
.muted { color: #64748b; } .err { color: #b91c1c; }
</style>
