<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">CRM 统计</div>
      <div class="biz-page__actions">
        <CrmNav />
        <el-button :loading="loading" @click="load">刷新</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-row :gutter="12">
        <el-col v-for="card in cards" :key="card.label" :xs="12" :sm="8" :md="6">
          <el-card shadow="never" class="stat-card">
            <div class="stat-card__n">{{ card.value }}</div>
            <div class="stat-card__l">{{ card.label }}</div>
          </el-card>
        </el-col>
      </el-row>
    </main>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { asOne, sailFail, type BizRow } from '@sail/api/bizDoc';
import { listStats } from '@sail/api/crm';
import { unpackSailResult } from '@sail/utils/sailResult';
import CrmNav from './CrmNav.vue';

defineOptions({ name: 'CrmStatsPage' });

const loading = ref(false);
const err = ref('');
const stats = ref<BizRow>({});

const cards = computed(() => {
  const funnel = (stats.value.Funnel || {}) as BizRow;
  return [
    { label: '线索', value: funnel.Leads ?? 0 },
    { label: '客户', value: funnel.Accounts ?? 0 },
    { label: '公海', value: funnel.InPool ?? 0 },
    { label: '联系人', value: funnel.Contacts ?? 0 },
    { label: '商机', value: funnel.Opps ?? 0 },
    { label: '产品', value: funnel.Skus ?? 0 },
    { label: '跟进', value: funnel.Follows ?? 0 },
    { label: '阶段', value: funnel.Stages ?? 0 },
    { label: '合同', value: stats.value.Deals ?? 0 },
    { label: '回款', value: stats.value.Receipts ?? 0 }
  ];
});

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listStats();
    const packed = unpackSailResult<BizRow>(data);
    if (sailFail(data)) {
      err.value = packed.message || '加载失败';
      stats.value = {};
      return;
    }
    stats.value = asOne(packed.entity) || {};
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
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
.stat-card { margin-bottom: 12px; text-align: center; }
.stat-card__n { font-size: 28px; font-weight: 600; line-height: 1.2; }
.stat-card__l { margin-top: 4px; color: var(--el-text-color-secondary); }
</style>
