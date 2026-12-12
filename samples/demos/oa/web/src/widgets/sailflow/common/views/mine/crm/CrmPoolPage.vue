<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">公海</div>
      <div class="biz-page__actions">
        <CrmNav />
        <el-button :loading="loading" @click="load">刷新</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert title="认领后客户离开公海，负责人改为当前用户。" type="info" show-icon :closable="false" class="biz-page__alert" />
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="rows" stripe border empty-text="公海为空">
        <el-table-column prop="AccountName" label="客户" min-width="180" />
        <el-table-column prop="Industry" label="行业" width="140" />
        <el-table-column prop="Remark" label="备注" min-width="180" show-overflow-tooltip />
        <el-table-column label="操作" width="100" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" :loading="claiming === String(row.AccountId)" @click="claim(row)">认领</el-button>
          </template>
        </el-table-column>
      </el-table>
    </main>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { ElMessage } from 'element-plus';
import { asRows, sailFail, type BizRow } from '@sail/api/bizDoc';
import { claimPool, listPool } from '@sail/api/crm';
import { unpackSailResult } from '@sail/utils/sailResult';
import CrmNav from './CrmNav.vue';

defineOptions({ name: 'CrmPoolPage' });

const loading = ref(false);
const claiming = ref('');
const err = ref('');
const rows = ref<BizRow[]>([]);

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listPool();
    const packed = unpackSailResult<BizRow[]>(data);
    if (sailFail(data)) {
      err.value = packed.message || '加载失败';
      rows.value = [];
      return;
    }
    rows.value = asRows(packed.entity);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

async function claim(row: BizRow) {
  const id = String(row.AccountId || '');
  claiming.value = id;
  try {
    const data = await claimPool(id);
    const packed = unpackSailResult(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '认领失败');
      return;
    }
    ElMessage.success('已认领');
    await load();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    claiming.value = '';
  }
}

onMounted(load);
</script>

<style scoped>
.biz-page { min-height: 100%; display: flex; flex-direction: column; background: var(--el-bg-color-page, #f5f7fa); }
.biz-page__bar { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 16px; border-bottom: 1px solid var(--el-border-color-lighter); background: #fff; flex-wrap: wrap; }
.biz-page__title { font-size: 16px; font-weight: 600; }
.biz-page__actions { display: flex; gap: 8px; flex-wrap: wrap; align-items: center; }
.biz-page__main { flex: 1; padding: 12px 16px; }
.biz-page__alert { margin-bottom: 12px; }
</style>
