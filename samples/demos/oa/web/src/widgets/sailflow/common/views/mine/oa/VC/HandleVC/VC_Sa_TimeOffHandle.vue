<template>
  <div v-loading="loading" class="sf-timeoff-handle">
    <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-timeoff-handle__alert" />
    <el-empty v-else-if="!row" description="未加载到请假单" :image-size="64" />
    <template v-else>
      <el-descriptions :column="2" border size="small">
        <el-descriptions-item label="单号">{{ row.ToffId }}</el-descriptions-item>
        <el-descriptions-item label="状态">
          <el-tag :type="docStatusType(row.DocStatus)" size="small">{{ docStatusLabel(row.DocStatus) }}</el-tag>
        </el-descriptions-item>
        <el-descriptions-item label="申请人">{{ row.ApplicantName || row.ApplicantId }}</el-descriptions-item>
        <el-descriptions-item label="类型">
          <el-select v-if="canEdit" v-model="edit.LeaveKind" size="small" style="width: 140px">
            <el-option :value="1" label="病假" />
            <el-option :value="2" label="事假" />
            <el-option :value="3" label="婚假" />
          </el-select>
          <span v-else>{{ timeOffKindLabel(row.LeaveKind) }}</span>
        </el-descriptions-item>
        <el-descriptions-item label="开始">
          <el-date-picker
            v-if="canEdit"
            v-model="edit.BeginAt"
            type="datetime"
            value-format="YYYY-MM-DDTHH:mm:ss"
            size="small"
          />
          <span v-else>{{ fmtTime(row.BeginAt) || '-' }}</span>
        </el-descriptions-item>
        <el-descriptions-item label="结束">
          <el-date-picker
            v-if="canEdit"
            v-model="edit.FinishAt"
            type="datetime"
            value-format="YYYY-MM-DDTHH:mm:ss"
            size="small"
          />
          <span v-else>{{ fmtTime(row.FinishAt) || '-' }}</span>
        </el-descriptions-item>
        <el-descriptions-item label="天数">{{ row.SpanDays }}</el-descriptions-item>
        <el-descriptions-item label="申请时间">{{ fmtTime(row.AppliedAt) || '-' }}</el-descriptions-item>
        <el-descriptions-item label="事由" :span="2">
          <el-input v-if="canEdit" v-model="edit.Excuse" type="textarea" :rows="2" />
          <span v-else>{{ row.Excuse || '-' }}</span>
        </el-descriptions-item>
        <el-descriptions-item label="流程进度">{{ row.FlowProgress || '-' }}</el-descriptions-item>
        <el-descriptions-item label="流程编号">{{ row.FlowNo || '-' }}</el-descriptions-item>
      </el-descriptions>
      <div v-if="hasBillFlow(row)" class="sf-timeoff-handle__flow">
        <div class="sf-timeoff-handle__flow-title">流程进度</div>
        <SailProcessProgress
          :process-instance-id="row.ProcInstId"
          :biz-pk="row.ToffId || resolvedId"
          biz-channel="TimeOff"
          :progress-text="row.FlowProgress"
          :flow-no="row.FlowNo"
        />
      </div>
      <div v-if="canEdit" class="sf-timeoff-handle__actions">
        <el-button type="primary" :loading="saving" @click="save">保存改单</el-button>
        <span class="sf-timeoff-handle__hint">草稿提交走发起弹窗；办理栏审批勿业务侧 Complete</span>
      </div>
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue';
import { ElMessage } from 'element-plus';
import { asOne, canTimeOffEdit, docStatusLabel, docStatusType, fmtTime, sailFail } from '@sail/api/bizDoc';
import { getTimeOff, timeOffKindLabel, updateTimeOff, type TimeOffRow } from '@sail/api/timeOff';
import { unpackSailResult } from '@sail/utils/sailResult';
import { hasBillFlow } from '@sail/utils/billFlow';
import SailProcessProgress from '@sail/components/handle/SailProcessProgress.vue';

const props = defineProps<{
  bizPk?: string | null;
  timeOffId?: string | null;
  editable?: boolean;
  mode?: string;
}>();
const resolvedId = computed(() => String(props.bizPk || props.timeOffId || '').trim());

const loading = ref(false);
const saving = ref(false);
const err = ref('');
const row = ref<TimeOffRow | null>(null);
const edit = reactive({ LeaveKind: 2, Excuse: '', BeginAt: '', FinishAt: '' });

const canEdit = computed(() => !!props.editable && canTimeOffEdit(row.value?.DocStatus));

function applyEdit(r: TimeOffRow) {
  edit.LeaveKind = Number(r.LeaveKind) || 2;
  edit.Excuse = String(r.Excuse || '');
  edit.BeginAt = r.BeginAt ? String(r.BeginAt).slice(0, 19) : '';
  edit.FinishAt = r.FinishAt ? String(r.FinishAt).slice(0, 19) : '';
}

async function load() {
  const id = resolvedId.value;
  if (!id) {
    row.value = null;
    return;
  }
  loading.value = true;
  err.value = '';
  try {
    const data = await getTimeOff(id);
    const packed = unpackSailResult<TimeOffRow>(data);
    if (sailFail(data)) {
      err.value = packed.message || '加载失败';
      row.value = null;
      return;
    }
    row.value = asOne<TimeOffRow>(packed.entity);
    if (row.value) applyEdit(row.value);
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
    row.value = null;
  } finally {
    loading.value = false;
  }
}

async function save() {
  if (!row.value?.ToffId) return;
  if (!edit.BeginAt || !edit.FinishAt || !edit.Excuse.trim()) {
    ElMessage.warning('请填写起止与事由');
    return;
  }
  saving.value = true;
  try {
    const data = await updateTimeOff({
      Id: String(row.value.ToffId),
      LeaveKind: edit.LeaveKind,
      Excuse: edit.Excuse,
      BeginAt: edit.BeginAt,
      FinishAt: edit.FinishAt
    });
    const packed = unpackSailResult<TimeOffRow>(data);
    if (sailFail(data)) {
      ElMessage.error(packed.message || '保存失败');
      return;
    }
    ElMessage.success('已保存');
    row.value = asOne<TimeOffRow>(packed.entity) || row.value;
    if (row.value) applyEdit(row.value);
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

watch(() => [props.bizPk, props.timeOffId], load);
onMounted(load);

defineExpose({ reload: load, row });
</script>

<style scoped>
.sf-timeoff-handle__alert { margin-bottom: 8px; }
.sf-timeoff-handle__flow { margin-top: 16px; }
.sf-timeoff-handle__flow-title { margin: 0 0 8px; font-weight: 600; }
.sf-timeoff-handle__actions { margin-top: 12px; display: flex; gap: 12px; align-items: center; flex-wrap: wrap; }
.sf-timeoff-handle__hint { font-size: 12px; color: var(--el-text-color-secondary); }
</style>
