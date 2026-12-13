<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">授权申请</div>
      <div class="biz-page__actions">
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="openCreate">新建并启流</el-button>
        <el-button @click="$router.push('/sail/task-todo')">待办</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert
        title="FormCode=PermRequest · 创建即启流。审批在公共办理壳，禁止本页 Complete。通过后请刷新令牌。"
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
        <el-table-column label="操作" width="140" fixed="right">
          <template #default="{ row }">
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
        <el-form-item label="流程Id"><el-input v-model="form.ProcessId" placeholder="默认 perm-request" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dlg = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="save">提交</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { listPermRequests, withdrawPermRequest, type PermRequestRow } from '@/service/api/oa-access';
import { request } from '@/service/request';

defineOptions({ name: 'AccessPermRequestsPage' });

const router = useRouter();
const loading = ref(false);
const saving = ref(false);
const err = ref('');
const rows = ref<PermRequestRow[]>([]);
const dlg = ref(false);
const form = reactive({
  TargetKind: 'Duty',
  TargetCode: '',
  Reason: '',
  ProcessId: 'perm-request'
});

function statusLabel(s?: number) {
  return ({ 10: '审批中', 20: '通过', 30: '驳回', 40: '撤回' } as Record<number, string>)[s ?? 0] ?? String(s);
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

async function save() {
  saving.value = true;
  try {
    await request({
      url: '/api/oa-access/perm-requests',
      method: 'post',
      data: {
        processId: form.ProcessId || 'perm-request',
        targetKind: form.TargetKind,
        targetCode: form.TargetCode,
        reason: form.Reason
      }
    });
    ElMessage.success('已提交并启流');
    dlg.value = false;
    await load();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

async function withdraw(row: PermRequestRow) {
  if (!row.Id) return;
  await withdrawPermRequest(String(row.Id));
  await load();
}

function goFlow(row: PermRequestRow) {
  router.push({ path: '/sail/process-detail', query: { processInstanceId: String((row as any).ProcInstId) } });
}

onMounted(load);
</script>

<style scoped>
.biz-page { min-height: 100%; display: flex; flex-direction: column; background: var(--el-bg-color-page, #f5f7fa); }
.biz-page__bar { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 10px 16px; border-bottom: 1px solid var(--el-border-color-lighter); background: var(--el-bg-color, #fff); }
.biz-page__title { font-size: 16px; font-weight: 600; }
.biz-page__main { flex: 1; padding: 12px 16px; }
.biz-page__alert { margin-bottom: 12px; }
</style>
