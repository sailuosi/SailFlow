<template>
  <div v-loading="loading" class="sf-crm-receipt-handle">
    <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-crm-receipt-handle__alert" />
    <el-empty v-else-if="!row" description="未加载到回款单" :image-size="64" />
    <el-descriptions v-else :column="2" border size="small">
      <el-descriptions-item label="回款号">{{ row.ReceiptNo || row.ReceiptId }}</el-descriptions-item>
      <el-descriptions-item label="状态">
        <el-tag :type="docStatusType(row.DocStatus)" size="small">{{ docStatusLabel(row.DocStatus) }}</el-tag>
      </el-descriptions-item>
      <el-descriptions-item label="合同">{{ row.DealName || row.DealId || '-' }}</el-descriptions-item>
      <el-descriptions-item label="客户">{{ row.AccountName || '-' }}</el-descriptions-item>
      <el-descriptions-item label="金额">{{ row.Amount }}</el-descriptions-item>
      <el-descriptions-item label="方式">{{ payWayLabel(row.PayWay) }}</el-descriptions-item>
      <el-descriptions-item label="到账">{{ fmtTime(row.ReceivedAt) || '-' }}</el-descriptions-item>
      <el-descriptions-item label="负责人">{{ row.OwnerName || '-' }}</el-descriptions-item>
      <el-descriptions-item label="备注" :span="2">{{ row.Remark || '-' }}</el-descriptions-item>
    </el-descriptions>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref, watch } from 'vue';
import { docStatusLabel, docStatusType, fmtTime, sailFail, type BizRow } from '@sail/api/bizDoc';
import { getReceipt, payWayLabel } from '@sail/api/crm';
import { unpackSailResult } from '@sail/utils/sailResult';

const props = defineProps<{ receiptId?: string | null; mode?: string }>();

const loading = ref(false);
const err = ref('');
const row = ref<BizRow | null>(null);

async function load() {
  const id = String(props.receiptId || '').trim();
  row.value = null;
  if (!id) return;
  loading.value = true;
  err.value = '';
  try {
    const data = await getReceipt(id);
    const packed = unpackSailResult<BizRow>(data);
    if (sailFail(data)) {
      err.value = packed.message || '加载失败';
      return;
    }
    row.value = packed.entity;
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

watch(() => props.receiptId, load);
onMounted(load);
defineExpose({ reload: load, row });
</script>

<style scoped>
.sf-crm-receipt-handle__alert { margin-bottom: 8px; }
</style>
