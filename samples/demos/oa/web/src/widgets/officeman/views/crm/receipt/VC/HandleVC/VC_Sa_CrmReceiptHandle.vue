<template>
  <div v-loading="loading" class="sf-crm-receipt-handle">
    <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-crm-receipt-handle__alert" />
    <el-empty v-else-if="!row" description="未加载到回款单" :image-size="64" />
    <template v-else>
      <el-descriptions :column="2" border size="small">
        <el-descriptions-item label="回款号">{{ row.ReceiptNo || row.Sa_CrmReceiptOID || '-' }}</el-descriptions-item>
        <el-descriptions-item label="状态">
          <el-tag :type="docStatusType(row.DocStatus)" size="small">{{ docStatusLabel(row.DocStatus) }}</el-tag>
        </el-descriptions-item>
        <el-descriptions-item label="合同">{{ row.DealName || row.DealOID || '-' }}</el-descriptions-item>
        <el-descriptions-item label="客户">{{ row.AccountName || '-' }}</el-descriptions-item>
        <el-descriptions-item label="金额">{{ row.Amount }}</el-descriptions-item>
        <el-descriptions-item label="方式">{{ payWayLabel(row.PayWay ?? row.ReturnType) }}</el-descriptions-item>
        <el-descriptions-item label="到账">{{ fmtTime(row.ReceivedAt) || '-' }}</el-descriptions-item>
        <el-descriptions-item label="负责人">{{ row.OwnerName || '-' }}</el-descriptions-item>
        <el-descriptions-item label="流程进度">{{ row.FlowProgress || '-' }}</el-descriptions-item>
        <el-descriptions-item label="流程状态">{{ row.FlowBizState ?? '-' }}</el-descriptions-item>
        <el-descriptions-item label="备注" :span="2">{{ row.Remark || '-' }}</el-descriptions-item>
      </el-descriptions>
      <div v-if="hasBillFlow(row)" class="sf-crm-receipt-handle__flow">
        <div class="sf-crm-receipt-handle__flow-title">流程进度</div>
        <SailProcessProgress
          :process-instance-id="row.ProcInstId"
          :biz-pk="row.Sa_CrmReceiptOID || bizPk"
          biz-channel="CrmReceipt"
          :progress-text="row.FlowProgress"
          :flow-no="row.FlowNo"
        />
      </div>
    </template>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref, watch } from 'vue';
import { docStatusLabel, docStatusType, fmtTime, type BizRow } from '@sail/api/bizDoc';
import { payWayLabel } from '@sail/api/crm';
import { hasBillFlow } from '@sail/utils/billFlow';
import SailProcessProgress from '@sail/components/handle/SailProcessProgress.vue';
import { queryBizSaCrmReceiptById } from '../../Page/Biz_Sa_CrmReceiptListapi.js';

const props = defineProps<{ bizPk?: string | null; mode?: string }>();

const loading = ref(false);
const err = ref('');
const row = ref<BizRow | null>(null);

function unwrapEntity(res: unknown): BizRow | null {
  if (!res || typeof res !== 'object') return null;
  const o = res as Record<string, unknown>;
  if (o.Status === -1 || o.status === -1) return null;
  const e = o.Entity ?? o.entity ?? o.Data ?? o.data;
  if (e && typeof e === 'object' && !Array.isArray(e)) return e as BizRow;
  if (!('Status' in o) && !('status' in o)) return o as BizRow;
  return null;
}

async function load() {
  const id = String(props.bizPk || '').trim();
  row.value = null;
  if (!id) return;
  loading.value = true;
  err.value = '';
  try {
    const data = await queryBizSaCrmReceiptById(id);
    const entity = unwrapEntity(data);
    if (!entity) {
      err.value = '未找到回款单';
      return;
    }
    row.value = entity;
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
.sf-crm-receipt-handle__alert { margin-bottom: 8px; }
.sf-crm-receipt-handle__flow { margin-top: 16px; }
.sf-crm-receipt-handle__flow-title { margin: 0 0 8px; font-weight: 600; }
</style>
