<template>
  <div v-loading="loading" class="sf-crm-deal-handle">
    <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-crm-deal-handle__alert" />
    <el-empty v-else-if="!row" description="未加载到合同" :image-size="64" />
    <template v-else>
      <el-descriptions :column="2" border size="small">
        <el-descriptions-item label="合同号">{{ row.DealNo || row.Sa_CrmDealOID || '-' }}</el-descriptions-item>
        <el-descriptions-item label="状态">
          <el-tag :type="docStatusType(row.DocStatus)" size="small">{{ docStatusLabel(row.DocStatus) }}</el-tag>
        </el-descriptions-item>
        <el-descriptions-item label="名称">{{ row.DealName || '-' }}</el-descriptions-item>
        <el-descriptions-item label="客户">{{ row.AccountName || '-' }}</el-descriptions-item>
        <el-descriptions-item label="金额">{{ row.Amount ?? row.TotalPrice ?? '-' }}</el-descriptions-item>
        <el-descriptions-item label="折扣%">{{ row.DiscountPct ?? '-' }}</el-descriptions-item>
        <el-descriptions-item label="甲方">{{ row.SignPartyA || '-' }}</el-descriptions-item>
        <el-descriptions-item label="乙方">{{ row.SignPartyB || '-' }}</el-descriptions-item>
        <el-descriptions-item label="负责人">{{ row.OwnerName || row.OwnerId || '-' }}</el-descriptions-item>
        <el-descriptions-item label="流程进度">{{ row.FlowProgress || '-' }}</el-descriptions-item>
        <el-descriptions-item label="流程状态">{{ row.FlowBizState ?? '-' }}</el-descriptions-item>
        <el-descriptions-item label="备注">{{ row.Remark || '-' }}</el-descriptions-item>
      </el-descriptions>
      <div v-if="hasBillFlow(row)" class="sf-crm-deal-handle__flow">
        <div class="sf-crm-deal-handle__flow-title">流程进度</div>
        <SailProcessProgress
          :process-instance-id="row.ProcInstId"
          :biz-pk="row.Sa_CrmDealOID || bizPk"
          biz-channel="CrmDeal"
          :progress-text="row.FlowProgress"
          :flow-no="row.FlowNo"
        />
      </div>
      <el-table :data="lines" size="small" border empty-text="无明细" class="sf-crm-deal-handle__lines">
        <el-table-column prop="SkuName" label="产品" min-width="140" />
        <el-table-column label="数量" width="80">
          <template #default="s">{{ s.row.Count ?? s.row.Qty ?? '-' }}</template>
        </el-table-column>
        <el-table-column prop="Price" label="单价" width="90" />
        <el-table-column prop="Amount" label="金额" width="100" />
      </el-table>
    </template>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref, watch } from 'vue';
import { docStatusLabel, docStatusType, type BizRow } from '@sail/api/bizDoc';
import { hasBillFlow } from '@sail/utils/billFlow';
import SailProcessProgress from '@sail/components/handle/SailProcessProgress.vue';
import {
  queryBizSaCrmDealById,
  queryBizSaCrmDealLines
} from '../../Page/Biz_Sa_CrmDealListapi.js';

const props = defineProps<{ bizPk?: string | null; mode?: string }>();

const loading = ref(false);
const err = ref('');
const row = ref<BizRow | null>(null);
const lines = ref<BizRow[]>([]);

function unwrapEntity(res: unknown): BizRow | null {
  if (!res || typeof res !== 'object') return null;
  const o = res as Record<string, unknown>;
  if (o.Status === -1 || o.status === -1) return null;
  const e = o.Entity ?? o.entity ?? o.Data ?? o.data;
  if (e && typeof e === 'object' && !Array.isArray(e)) return e as BizRow;
  if (!('Status' in o) && !('status' in o)) return o as BizRow;
  return null;
}

function unwrapList(res: unknown): BizRow[] {
  if (Array.isArray(res)) return res as BizRow[];
  if (!res || typeof res !== 'object') return [];
  const o = res as Record<string, unknown>;
  const e = o.Entity ?? o.entity ?? o.Records ?? o.records ?? o.Items ?? o.items;
  return Array.isArray(e) ? (e as BizRow[]) : [];
}

async function load() {
  const id = String(props.bizPk || '').trim();
  row.value = null;
  lines.value = [];
  if (!id) return;
  loading.value = true;
  err.value = '';
  try {
    const data = await queryBizSaCrmDealById(id);
    const entity = unwrapEntity(data);
    if (!entity) {
      err.value = '未找到合同';
      return;
    }
    row.value = entity;
    const lineData = await queryBizSaCrmDealLines(id);
    lines.value = unwrapList(lineData);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

watch(() => props.bizPk, load);
onMounted(load);
defineExpose({ reload: load, row });
</script>

<style scoped>
.sf-crm-deal-handle__alert { margin-bottom: 8px; }
.sf-crm-deal-handle__flow { margin-top: 16px; }
.sf-crm-deal-handle__flow-title { margin: 0 0 8px; font-weight: 600; }
.sf-crm-deal-handle__lines { margin-top: 12px; }
</style>
