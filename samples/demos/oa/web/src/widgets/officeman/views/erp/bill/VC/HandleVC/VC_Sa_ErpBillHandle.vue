<template>
  <div v-loading="loading" class="sf-erp-bill-handle">
    <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-erp-bill-handle__alert" />
    <el-empty v-else-if="!row" description="未加载到单据" :image-size="64" />
    <template v-else>
      <el-descriptions :column="2" border size="small">
        <el-descriptions-item label="单号">{{ row.BillNo || '-' }}</el-descriptions-item>
        <el-descriptions-item label="状态">
          <el-tag :type="docStatusType(row.DocStatus)" size="small">{{ docStatusLabel(row.DocStatus) }}</el-tag>
        </el-descriptions-item>
        <el-descriptions-item label="种类">{{ kindTitle || bizChannel || '-' }}</el-descriptions-item>
        <el-descriptions-item label="标题">{{ row.Title || '-' }}</el-descriptions-item>
        <el-descriptions-item label="往来">{{ row.PartnerName || '-' }}</el-descriptions-item>
        <el-descriptions-item label="仓库">{{ row.WarehouseName || row.WhName || '-' }}</el-descriptions-item>
        <el-descriptions-item label="金额">{{ row.Amount ?? '-' }}</el-descriptions-item>
        <el-descriptions-item label="负责人">{{ row.OwnerName || '-' }}</el-descriptions-item>
        <el-descriptions-item label="流程进度">{{ row.FlowProgress || '-' }}</el-descriptions-item>
        <el-descriptions-item label="流程状态">{{ row.FlowBizState ?? '-' }}</el-descriptions-item>
        <el-descriptions-item label="备注" :span="2">{{ row.Remark || '-' }}</el-descriptions-item>
      </el-descriptions>
      <div v-if="hasBillFlow(row)" class="sf-erp-bill-handle__flow">
        <div class="sf-erp-bill-handle__flow-title">流程进度</div>
        <SailProcessProgress
          :process-instance-id="String(row.ProcInstId || '')"
          :biz-pk="String(row[oidOf(row)] || bizPk || '')"
          :biz-channel="bizChannel || ''"
          :progress-text="String(row.FlowProgress || '')"
          :flow-no="String(row.FlowNo || '')"
        />
      </div>
      <el-table :data="lines" size="small" border empty-text="无明细" class="sf-erp-bill-handle__lines">
        <el-table-column label="物料" min-width="140">
          <template #default="s">{{ s.row.ProductName || s.row.ItemName || s.row.SkuName || '-' }}</template>
        </el-table-column>
        <el-table-column label="数量" width="80">
          <template #default="s">{{ s.row.Count ?? s.row.Qty ?? '-' }}</template>
        </el-table-column>
        <el-table-column prop="Price" label="单价" width="90" />
        <el-table-column prop="Amount" label="金额" width="100" />
        <el-table-column label="仓库" width="100">
          <template #default="s">{{ s.row.WarehouseName || s.row.WhName || '-' }}</template>
        </el-table-column>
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
  resolveErpDocLoader,
  unwrapBizEntity,
  unwrapBizList
} from '../../erpDocHandleApi';

const props = defineProps<{
  bizPk?: string | null;
  bizChannel?: string | null;
  mode?: string;
}>();

const loading = ref(false);
const err = ref('');
const row = ref<BizRow | null>(null);
const lines = ref<BizRow[]>([]);
const kindTitle = ref('');

function oidOf(entity: BizRow) {
  const keys = Object.keys(entity || {});
  return keys.find(k => /^Sa_Erp.+OID$/i.test(k)) || keys.find(k => /OID$/i.test(k)) || '';
}

async function load() {
  const id = String(props.bizPk || '').trim();
  row.value = null;
  lines.value = [];
  kindTitle.value = '';
  if (!id) return;
  loading.value = true;
  err.value = '';
  try {
    const loader = await resolveErpDocLoader(props.bizChannel);
    if (!loader) {
      err.value = `未知 ERP 单据类型：${props.bizChannel || '(空)'}`;
      return;
    }
    kindTitle.value = loader.title;
    const data = await loader.qone(id);
    const entity = unwrapBizEntity(data);
    if (!entity) {
      err.value = '未找到单据';
      return;
    }
    row.value = entity as BizRow;
    const lineData = await loader.qlines(id);
    lines.value = unwrapBizList(lineData) as BizRow[];
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

watch(() => [props.bizPk, props.bizChannel], load);
onMounted(load);
defineExpose({ reload: load, row });
</script>

<style scoped>
.sf-erp-bill-handle__alert { margin-bottom: 8px; }
.sf-erp-bill-handle__flow { margin-top: 16px; }
.sf-erp-bill-handle__flow-title { margin: 0 0 8px; font-weight: 600; }
.sf-erp-bill-handle__lines { margin-top: 12px; }
</style>
