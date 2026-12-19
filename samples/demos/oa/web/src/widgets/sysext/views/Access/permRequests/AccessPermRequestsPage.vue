<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">授权申请</div>
      <div class="biz-page__actions">
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="openCreate">新建申请</el-button>
        <el-button @click="$router.push('/sail/task-todo')">待办</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert
        title="先保存草稿，再提交审批。草稿或驳回可再发起；审批中不可再次发起。审批在公共办理壳，禁止本页 Complete。通过后请刷新令牌。"
        type="info"
        show-icon
        :closable="false"
        class="biz-page__alert"
      />
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无申请">
        <el-table-column prop="Id" label="单号" min-width="160" show-overflow-tooltip />
        <el-table-column prop="ApplicantName" label="申请人" width="100" />
        <el-table-column prop="TargetKind" label="类型" width="90" />
        <el-table-column prop="TargetCode" label="目标" min-width="120" show-overflow-tooltip />
        <el-table-column prop="Reason" label="原因" min-width="140" show-overflow-tooltip />
        <el-table-column label="状态" width="90">
          <template #default="{ row }">{{ statusLabel(row.DocStatus) }}</template>
        </el-table-column>
        <el-table-column label="流程进度" min-width="140" show-overflow-tooltip>
          <template #default="{ row }">{{ row.FlowProgress || '-' }}</template>
        </el-table-column>
        <el-table-column label="操作" width="240" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="openView(row)">详情</el-button>
            <el-button v-if="canSubmitRow(row)" link type="success" @click="submitRow(row)">提交</el-button>
            <el-button v-if="row.DocStatus === 10" link type="warning" @click="withdraw(row)">撤回</el-button>
            <el-button v-if="row.ProcInstId" link type="primary" @click="goFlow(row)">流程</el-button>
          </template>
        </el-table-column>
      </el-table>
    </main>

    <el-dialog v-model="dlg" title="授权申请" width="520px">
      <el-form label-width="100px">
        <el-form-item label="目标类型">
          <el-select v-model="form.TargetKind">
            <el-option label="Duty" value="Duty" />
            <el-option label="PostType" value="PostType" />
          </el-select>
        </el-form-item>
        <el-form-item label="目标编码"><el-input v-model="form.TargetCode" /></el-form-item>
        <el-form-item label="原因"><el-input v-model="form.Reason" type="textarea" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dlg = false">取消</el-button>
        <el-button :loading="saving" @click="saveDraft">保存草稿</el-button>
        <el-button type="primary" :loading="saving" @click="saveAndStart">提交审批</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="viewVisible" title="授权申请详情" width="760px">
      <template v-if="viewRow">
        <el-descriptions :column="2" border size="small">
          <el-descriptions-item label="单号">{{ viewRow.Id }}</el-descriptions-item>
          <el-descriptions-item label="状态">{{ statusLabel(viewRow.DocStatus) }}</el-descriptions-item>
          <el-descriptions-item label="申请人">{{ viewRow.ApplicantName || viewRow.ApplicantId }}</el-descriptions-item>
          <el-descriptions-item label="类型">{{ viewRow.TargetKind }}</el-descriptions-item>
          <el-descriptions-item label="目标">{{ viewRow.TargetCode || '-' }}</el-descriptions-item>
          <el-descriptions-item label="流程进度">{{ viewRow.FlowProgress || '-' }}</el-descriptions-item>
          <el-descriptions-item label="原因" :span="2">{{ viewRow.Reason || '-' }}</el-descriptions-item>
        </el-descriptions>
        <div v-if="hasBillFlow(viewRow)" class="biz-page__flow">
          <SailProcessProgress
            :process-instance-id="viewRow.ProcInstId"
            :biz-pk="viewRow.Id"
            biz-channel="PermRequest"
            :progress-text="viewRow.FlowProgress"
            :flow-no="viewRow.FlowNo"
          />
        </div>
      </template>
    </el-dialog>

    <BizStartDialog
      v-model="startVisible"
      biz-key="PermRequest"
      :biz-pk="startId"
      :after-start="afterPermRequestStartBind"
      @done="onStartDone"
    />
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import {
  listPermRequests,
  savePermRequestDraft,
  withdrawPermRequest,
  type PermRequestRow
} from '@/service/api/oa-access';
import { afterPermRequestStartBind, canSubmitBill } from '@sail/api/bizStart';
import { hasBillFlow } from '@sail/utils/billFlow';
import BizStartDialog from '@sail/components/start/BizStartDialog.vue';
import SailProcessProgress from '@sail/components/handle/SailProcessProgress.vue';

defineOptions({ name: 'AccessPermRequestsPage' });

const router = useRouter();
const loading = ref(false);
const saving = ref(false);
const err = ref('');
const rows = ref<PermRequestRow[]>([]);
const dlg = ref(false);
const startVisible = ref(false);
const startId = ref('');
const viewVisible = ref(false);
const viewRow = ref<PermRequestRow | null>(null);
const form = reactive({
  TargetKind: 'Duty',
  TargetCode: '',
  Reason: ''
});

function statusLabel(s?: number) {
  return ({ 0: '草稿', 10: '审批中', 20: '通过', 30: '驳回', 40: '撤回' } as Record<number, string>)[s ?? 0] ?? String(s);
}

function canSubmitRow(row: PermRequestRow) {
  return canSubmitBill(row as Record<string, unknown>);
}

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listPermRequests();
    rows.value = Array.isArray(data) ? data : [];
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

function openCreate() {
  form.TargetCode = '';
  form.Reason = '';
  dlg.value = true;
}

async function persistDraft() {
  if (!form.TargetCode.trim() || !form.Reason.trim()) {
    ElMessage.warning('请填写目标编码与原因');
    return null;
  }
  saving.value = true;
  try {
    return await savePermRequestDraft({
      targetKind: form.TargetKind,
      targetCode: form.TargetCode.trim(),
      reason: form.Reason.trim()
    });
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
    return null;
  } finally {
    saving.value = false;
  }
}

async function saveDraft() {
  const row = await persistDraft();
  if (!row?.Id) return;
  ElMessage.success('草稿已保存');
  dlg.value = false;
  await load();
}

async function saveAndStart() {
  const row = await persistDraft();
  if (!row?.Id) return;
  dlg.value = false;
  startId.value = String(row.Id);
  startVisible.value = true;
  await load();
}

function submitRow(row: PermRequestRow) {
  if (!row.Id) return;
  if (!canSubmitRow(row)) {
    ElMessage.warning('授权申请已发起审批，不能再次发起');
    return;
  }
  startId.value = String(row.Id);
  startVisible.value = true;
}

function openView(row: PermRequestRow) {
  viewRow.value = row;
  viewVisible.value = true;
}

async function withdraw(row: PermRequestRow) {
  if (!row.Id) return;
  await withdrawPermRequest(String(row.Id));
  await load();
}

function goFlow(row: PermRequestRow) {
  router.push({ path: '/sail/process-detail', query: { processInstanceId: String(row.ProcInstId || '') } });
}

async function onStartDone() {
  await load();
}

onMounted(load);
</script>

<style scoped>
.biz-page { min-height: 100%; display: flex; flex-direction: column; background: var(--el-bg-color-page, #f5f7fa); }
.biz-page__bar { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 16px; border-bottom: 1px solid var(--el-border-color-lighter); background: var(--el-bg-color, #fff); }
.biz-page__title { font-size: 16px; font-weight: 600; }
.biz-page__main { flex: 1; padding: 12px 16px; }
.biz-page__alert { margin-bottom: 12px; }
.biz-page__flow { margin-top: 16px; }
</style>
