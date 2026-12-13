<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">权限目录</div>
      <div class="biz-page__actions">
        <el-button :loading="loading" @click="load">刷新</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert
        title="真源：SysMenu.Permission（菜单/按钮）。新 API 须挂 [Permission]，见 doc/access/开发约定-权限码.md。"
        type="info"
        show-icon
        :closable="false"
        class="biz-page__alert"
      />
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-input v-model="keyword" clearable placeholder="按码/标题筛选" class="biz-page__filter" />
      <el-table v-loading="loading" :data="filtered" stripe border empty-text="暂无权限码">
        <el-table-column prop="Code" label="权限码" min-width="220" show-overflow-tooltip />
        <el-table-column prop="Title" label="标题" min-width="140" show-overflow-tooltip />
        <el-table-column label="类型" width="90">
          <template #default="{ row }">{{ row.MenuType === 3 ? '按钮' : '菜单' }}</template>
        </el-table-column>
        <el-table-column prop="MenuPath" label="路径" min-width="160" show-overflow-tooltip />
        <el-table-column label="来源" min-width="180" show-overflow-tooltip>
          <template #default="{ row }">{{ (row.Sources || []).join('、') }}</template>
        </el-table-column>
      </el-table>
    </main>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { listPermissionCatalog, type PermissionCatalogItem } from '@/service/api/oa-access';

defineOptions({ name: 'AccessPermissionsPage' });

const loading = ref(false);
const err = ref('');
const rows = ref<PermissionCatalogItem[]>([]);
const keyword = ref('');

const filtered = computed(() => {
  const k = keyword.value.trim().toLowerCase();
  if (!k) return rows.value;
  return rows.value.filter(
    r =>
      (r.Code || '').toLowerCase().includes(k) ||
      (r.Title || '').toLowerCase().includes(k) ||
      (r.MenuPath || '').toLowerCase().includes(k)
  );
});

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listPermissionCatalog();
    rows.value = Array.isArray(data) ? data : [];
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
    rows.value = [];
  } finally {
    loading.value = false;
  }
}

onMounted(load);
</script>

<style scoped>
.biz-page { min-height: 100%; display: flex; flex-direction: column; background: var(--el-bg-color-page, #f5f7fa); }
.biz-page__bar { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 16px; border-bottom: 1px solid var(--el-border-color-lighter); background: var(--el-bg-color, #fff); }
.biz-page__title { font-size: 16px; font-weight: 600; }
.biz-page__main { flex: 1; padding: 12px 16px; }
.biz-page__alert { margin-bottom: 12px; }
.biz-page__filter { max-width: 320px; margin-bottom: 12px; }
</style>
