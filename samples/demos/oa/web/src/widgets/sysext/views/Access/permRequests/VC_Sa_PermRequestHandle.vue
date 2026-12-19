<template>
  <div v-loading="loading" class="sf-perm-handle">
    <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-perm-handle__alert" />
    <el-empty v-else-if="!row" description="未加载到授权申请" :image-size="64" />
    <template v-else>
      <el-descriptions :column="2" border size="small">
        <el-descriptions-item label="单号">{{ row.Id }}</el-descriptions-item>
        <el-descriptions-item label="状态">{{ statusLabel(row.DocStatus) }}</el-descriptions-item>
        <el-descriptions-item label="申请人">{{ row.ApplicantName || row.ApplicantId }}</el-descriptions-item>
        <el-descriptions-item label="类型">{{ row.TargetKind }}</el-descriptions-item>
        <el-descriptions-item label="目标">{{ row.TargetCode || '-' }}</el-descriptions-item>
        <el-descriptions-item label="流程进度">{{ row.FlowProgress || '-' }}</el-descriptions-item>
        <el-descriptions-item label="原因" :span="2">{{ row.Reason || '-' }}</el-descriptions-item>
      </el-descriptions>
      <div v-if="hasBillFlow(row)" class="sf-perm-handle__flow">
        <div class="sf-perm-handle__flow-title">流程进度</div>
        <SailProcessProgress
          :process-instance-id="row.ProcInstId"
          :biz-pk="row.Id || resolvedId"
          biz-channel="PermRequest"
          :progress-text="row.FlowProgress"
          :flow-no="row.FlowNo"
        />
      </div>
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { getPermRequest, type PermRequestRow } from '@/service/api/oa-access';
import { hasBillFlow } from '@sail/utils/billFlow';
import SailProcessProgress from '@sail/components/handle/SailProcessProgress.vue';

const props = defineProps<{
  bizPk?: string | null;
  permRequestId?: string | null;
  mode?: string;
}>();

const resolvedId = computed(() => String(props.bizPk || props.permRequestId || '').trim());
const loading = ref(false);
const err = ref('');
const row = ref<PermRequestRow | null>(null);

function statusLabel(s?: number) {
  return ({ 0: '草稿', 10: '审批中', 20: '通过', 30: '驳回', 40: '撤回' } as Record<number, string>)[s ?? 0] ?? String(s);
}

async function load() {
  const id = resolvedId.value;
  row.value = null;
  if (!id) return;
  loading.value = true;
  err.value = '';
  try {
    row.value = await getPermRequest(id);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
    row.value = null;
  } finally {
    loading.value = false;
  }
}

watch(() => [props.bizPk, props.permRequestId], load);
onMounted(load);
defineExpose({ reload: load, row });
</script>

<style scoped>
.sf-perm-handle__alert { margin-bottom: 8px; }
.sf-perm-handle__flow { margin-top: 16px; }
.sf-perm-handle__flow-title { margin: 0 0 8px; font-weight: 600; }
</style>
