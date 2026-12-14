<template>
  <div v-loading="loading" class="sf-erp-bill-handle">
    <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-erp-bill-handle__alert" />
    <el-empty v-else-if="!row" description="未加载到单据" :image-size="64" />
    <template v-else>
      <el-descriptions :column="2" border size="small">
        <el-descriptions-item label="单号">{{ row.BillNo || row.BillId }}</el-descriptions-item>
        <el-descriptions-item label="状态">
          <el-tag :type="docStatusType(row.DocStatus)" size="small">{{ docStatusLabel(row.DocStatus) }}</el-tag>
        </el-descriptions-item>
        <el-descriptions-item label="种类">{{ erpKindTitle(row.BillKind) }}</el-descriptions-item>
        <el-descriptions-item label="标题">{{ row.Title || '-' }}</el-descriptions-item>
        <el-descriptions-item label="往来">{{ row.PartnerName || '-' }}</el-descriptions-item>
        <el-descriptions-item label="仓库">{{ row.WhName || '-' }}</el-descriptions-item>
        <el-descriptions-item label="金额">{{ row.Amount }}</el-descriptions-item>
        <el-descriptions-item label="数量">{{ row.Qty }}</el-descriptions-item>
        <el-descriptions-item label="负责人">{{ row.OwnerName || '-' }}</el-descriptions-item>
        <el-descriptions-item label="备注">{{ row.Remark || '-' }}</el-descriptions-item>
      </el-descriptions>
      <el-table :data="lines" size="small" border empty-text="无明细" class="sf-erp-bill-handle__lines">
        <el-table-column prop="ItemName" label="物料" min-width="140" />
        <el-table-column prop="Qty" label="数量" width="80" />
        <el-table-column prop="Price" label="单价" width="90" />
        <el-table-column prop="Amount" label="金额" width="100" />
        <el-table-column prop="WhName" label="仓库" width="100" />
      </el-table>
    </template>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref, watch } from 'vue';
import { asOne, asRows, docStatusLabel, docStatusType, sailFail, type BizRow } from '@sail/api/bizDoc';
import { erpKindTitle, getBill, listBillLines } from '@sail/api/erp';
import { unpackSailResult } from '@sail/utils/sailResult';

const props = defineProps<{ billId?: string | null; mode?: string }>();

const loading = ref(false);
const err = ref('');
const row = ref<BizRow | null>(null);
const lines = ref<BizRow[]>([]);

async function load() {
  const id = String(props.billId || '').trim();
  row.value = null;
  lines.value = [];
  if (!id) return;
  loading.value = true;
  err.value = '';
  try {
    const data = await getBill(id);
    const packed = unpackSailResult<BizRow>(data);
    if (sailFail(data)) {
      err.value = packed.message || '加载失败';
      return;
    }
    row.value = asOne(packed.entity);
    const lineData = await listBillLines(id);
    const linePacked = unpackSailResult<BizRow[]>(lineData);
    lines.value = sailFail(lineData) ? [] : asRows(linePacked.entity);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

watch(() => props.billId, load);
onMounted(load);
defineExpose({ reload: load, row });
</script>

<style scoped>
.sf-erp-bill-handle__alert { margin-bottom: 8px; }
.sf-erp-bill-handle__lines { margin-top: 12px; }
</style>
