<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">访问策略</div>
      <div class="biz-page__actions">
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="openCreate">新建（默认 LogOnly）</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert title="认证后中间件求值；Deny 拦请求。新建默认只记录。关 OaAccess:AccessPolicyEnabled 可逃生。" type="info" show-icon :closable="false" class="biz-page__alert" />
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无策略">
        <el-table-column prop="Code" label="编码" min-width="140" />
        <el-table-column prop="Name" label="名称" min-width="140" />
        <el-table-column prop="Priority" label="优先级" width="80" />
        <el-table-column prop="Action" label="动作" width="90" />
        <el-table-column prop="Status" label="状态" width="90" />
        <el-table-column label="操作" width="280" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="setAction(row, 'Deny')">Deny</el-button>
            <el-button link type="primary" @click="setAction(row, 'Allow')">Allow</el-button>
            <el-button link type="primary" @click="setAction(row, 'LogOnly')">LogOnly</el-button>
            <el-button link @click="toggleStatus(row)">{{ row.Status === 'Active' ? '停用' : '启用' }}</el-button>
            <el-button link type="danger" @click="remove(row)">删</el-button>
          </template>
        </el-table-column>
      </el-table>
    </main>

    <el-dialog v-model="dlg" title="新建策略" width="520px">
      <el-form label-width="90px">
        <el-form-item label="编码"><el-input v-model="form.Code" /></el-form-item>
        <el-form-item label="名称"><el-input v-model="form.Name" /></el-form-item>
        <el-form-item label="优先级"><el-input-number v-model="form.Priority" :min="0" /></el-form-item>
        <el-form-item label="条件JSON"><el-input v-model="form.ConditionGroupsJson" type="textarea" :rows="4" placeholder='[{"conditions":[{"attr":"resource.path","op":"eq","value":"/api/demo"}]}]' /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dlg = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="save">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage } from 'element-plus';
import {
  createPolicy,
  deletePolicy,
  listPolicies,
  setPolicyAction,
  setPolicyStatus,
  type AccessPolicyRow
} from '@/service/api/oa-access';

defineOptions({ name: 'AccessPoliciesPage' });

const loading = ref(false);
const saving = ref(false);
const err = ref('');
const rows = ref<AccessPolicyRow[]>([]);
const dlg = ref(false);
const form = reactive<AccessPolicyRow>({ Code: '', Name: '', Priority: 50, ConditionGroupsJson: '[]' });

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listPolicies();
    rows.value = Array.isArray(data) ? data : [];
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

function openCreate() {
  form.Code = '';
  form.Name = '';
  form.Priority = 50;
  form.ConditionGroupsJson = '[{"conditions":[{"attr":"environment.weekday","op":"in","value":"6,7"}]}]';
  dlg.value = true;
}

async function save() {
  saving.value = true;
  try {
    await createPolicy({ ...form });
    ElMessage.success('已创建（LogOnly）');
    dlg.value = false;
    await load();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

async function setAction(row: AccessPolicyRow, action: string) {
  if (!row.Id) return;
  await setPolicyAction(row.Id, action);
  await load();
}

async function toggleStatus(row: AccessPolicyRow) {
  if (!row.Id) return;
  await setPolicyStatus(row.Id, row.Status === 'Active' ? 'Disabled' : 'Active');
  await load();
}

async function remove(row: AccessPolicyRow) {
  if (!row.Id) return;
  await deletePolicy(row.Id);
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
</style>
