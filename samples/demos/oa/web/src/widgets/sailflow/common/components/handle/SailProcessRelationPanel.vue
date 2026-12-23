<script setup lang="ts">
import { ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import { formatTime } from '@sail/utils/formatTime';
import { unpackSailResult } from '@sail/utils/sailResult';
import { deleteProcessRelation, listProcessRelations } from '@sail/api/relation';
import ProcessInstancePickerDialog from '@sail/components/handle/ProcessInstancePickerDialog.vue';
import { PROCESS_STATE, field } from '@sail/components/handle/useSailHandleWorkbench';

defineOptions({ name: 'SailProcessRelationPanel' });

const props = withDefaults(
  defineProps<{
    processInstanceId?: string | null;
    readonly?: boolean;
  }>(),
  { processInstanceId: undefined, readonly: false }
);

const router = useRouter();
const relations = ref<Record<string, unknown>[]>([]);
const relationsLoading = ref(false);
const relatePickerRef = ref<InstanceType<typeof ProcessInstancePickerDialog> | null>(null);

function relatedStateLabel(raw: unknown) {
  const n = Number(raw);
  return Number.isFinite(n) ? PROCESS_STATE[n]?.label || String(n) : '—';
}

async function loadRelations() {
  const pi = String(props.processInstanceId || '').trim();
  if (!pi) {
    relations.value = [];
    return;
  }
  relationsLoading.value = true;
  try {
    const data = await listProcessRelations(pi);
    const r = unpackSailResult<Record<string, unknown>[]>(data);
    relations.value = r.ok && Array.isArray(r.entity) ? r.entity : [];
  } catch {
    relations.value = [];
  } finally {
    relationsLoading.value = false;
  }
}

function openRelatePicker() {
  const pi = String(props.processInstanceId || '').trim();
  if (!pi) {
    ElMessage.warning('缺少流程实例');
    return;
  }
  relatePickerRef.value?.open({ sourcePiId: pi, excludePiId: pi });
}

function openRelatedDetail(row: Record<string, unknown>) {
  const targetPi = String(field(row, 'TargetPiId', 'targetPiId') || '').trim();
  if (!targetPi) return;
  router.push({ path: '/sail/process-detail', query: { processInstanceId: targetPi } });
}

async function unlinkRelation(row: Record<string, unknown>) {
  const id = String(field(row, 'Id', 'id') || '').trim();
  const sourcePiId = String(field(row, 'SourcePiId', 'sourcePiId') || props.processInstanceId || '');
  const targetPiId = String(field(row, 'TargetPiId', 'targetPiId') || '').trim();
  try {
    await ElMessageBox.confirm('确认取消该关联？', '取消关联', { type: 'warning' });
  } catch {
    return;
  }
  try {
    const data = await deleteProcessRelation({
      id: id || undefined,
      sourcePiId: sourcePiId || undefined,
      targetPiId: targetPiId || undefined
    });
    const r = unpackSailResult(data);
    if (!r.ok) throw new Error(r.message || '取消失败');
    ElMessage.success('已取消关联');
    await loadRelations();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

watch(
  () => props.processInstanceId,
  () => {
    loadRelations();
  },
  { immediate: true }
);

defineExpose({ openRelatePicker, loadRelations });
</script>

<template>
  <div class="sf-relation-panel">
    <div v-if="!readonly && processInstanceId" class="sf-relation-panel__toolbar sf-no-print">
      <ElButton type="primary" plain size="small" @click="openRelatePicker">关联流程</ElButton>
    </div>
    <ElTable
      v-loading="relationsLoading"
      :data="relations"
      size="small"
      :empty-text="readonly ? '暂无关联流程' : '暂无关联流程（可在工具栏点击「关联流程」添加）'"
    >
      <ElTableColumn label="标题" min-width="160" show-overflow-tooltip>
        <template #default="{ row }">
          {{ field(row, 'TargetTitle', 'targetTitle') || field(row, 'TargetProcessName', 'targetProcessName') || '—' }}
        </template>
      </ElTableColumn>
      <ElTableColumn label="流程" min-width="120" show-overflow-tooltip>
        <template #default="{ row }">
          {{ field(row, 'TargetProcessName', 'targetProcessName') || '—' }}
        </template>
      </ElTableColumn>
      <ElTableColumn label="状态" width="90">
        <template #default="{ row }">
          {{ relatedStateLabel(field(row, 'TargetProcessState', 'targetProcessState')) }}
        </template>
      </ElTableColumn>
      <ElTableColumn label="关联人" width="100" show-overflow-tooltip>
        <template #default="{ row }">
          {{ field(row, 'CreatorName', 'creatorName') || field(row, 'CreatorId', 'creatorId') || '—' }}
        </template>
      </ElTableColumn>
      <ElTableColumn label="关联时间" width="150">
        <template #default="{ row }">
          {{ formatTime(field(row, 'CreatedAt', 'createdAt')) }}
        </template>
      </ElTableColumn>
      <ElTableColumn label="操作" :width="readonly ? 80 : 150" fixed="right">
        <template #default="{ row }">
          <ElLink type="primary" @click="openRelatedDetail(row)">打开</ElLink>
          <ElLink v-if="!readonly" type="danger" class="sf-relation-panel__unlink" @click="unlinkRelation(row)">
            取消关联
          </ElLink>
        </template>
      </ElTableColumn>
    </ElTable>
    <ProcessInstancePickerDialog v-if="!readonly" ref="relatePickerRef" @done="loadRelations" />
  </div>
</template>

<style scoped>
.sf-relation-panel__toolbar {
  margin-bottom: 10px;
}
.sf-relation-panel__unlink {
  margin-left: 10px;
}
</style>
