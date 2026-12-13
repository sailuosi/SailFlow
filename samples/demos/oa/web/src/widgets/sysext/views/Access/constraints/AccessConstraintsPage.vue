<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">约束规则</div>
      <div class="biz-page__actions">
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="openCreate">新建</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert title="首批 SSD / Cardinality；挂 AuthBag 职责写与岗位分配。RequireApproval 转授权申请。" type="info" show-icon :closable="false" class="biz-page__alert" />
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无规则">
        <el-table-column prop="Code" label="编码" min-width="120" />
        <el-table-column prop="Name" label="名称" min-width="120" />
        <el-table-column prop="RuleType" label="类型" width="110" />
        <el-table-column prop="ViolationMode" label="违规" width="130" />
        <el-table-column prop="MaxCount" label="上限" width="70" />
        <el-table-column prop="Status" label="状态" width="90" />
        <el-table-column label="操作" width="160" fixed="right">
          <template #default="{ row }">
            <el-button link @click="toggle(row)">{{ row.Status === 'Active' ? '停用' : '启用' }}</el-button>
            <el-button link type="danger" @click="remove(row)">删</el-button>
          </template>
        </el-table-column>
      </el-table>
    </main>

    <el-dialog v-model="dlg" title="新建约束" width="560px">
      <el-form label-width="100px">
        <el-form-item label="编码"><el-input v-model="form.Code" /></el-form-item>
        <el-form-item label="名称"><el-input v-model="form.Name" /></el-form-item>
        <el-form-item label="类型">
          <el-select v-model="form.RuleType">
            <el-option label="Ssd" value="Ssd" />
            <el-option label="Cardinality" value="Cardinality" />
          </el-select>
        </el-form-item>
        <el-form-item label="违规处理">
          <el-select v-model="form.ViolationMode">
            <el-option label="Deny" value="Deny" />
            <el-option label="Warning" value="Warning" />
            <el-option label="Log" value="Log" />
            <el-option label="RequireApproval" value="RequireApproval" />
          </el-select>
        </el-form-item>
        <el-form-item label="上限"><el-input-number v-model="form.MaxCount" :min="0" /></el-form-item>
        <el-form-item label="目标类型">
          <el-select v-model="item.TargetKind">
            <el-option label="Duty" value="Duty" />
            <el-option label="PostType" value="PostType" />
          </el-select>
        </el-form-item>
        <el-form-item label="目标编码"><el-input v-model="item.TargetCode" placeholder="Duty Code 或 PostType 码" /></el-form-item>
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
  createConstraint,
  deleteConstraint,
  listConstraints,
  setConstraintStatus,
  type ConstraintRuleRow
} from '@/service/api/oa-access';

defineOptions({ name: 'AccessConstraintsPage' });

const loading = ref(false);
const saving = ref(false);
const err = ref('');
const rows = ref<ConstraintRuleRow[]>([]);
const dlg = ref(false);
const form = reactive<ConstraintRuleRow>({
  Code: '',
  Name: '',
  RuleType: 'Ssd',
  ViolationMode: 'Deny',
  MaxCount: 1,
  Priority: 10
});
const item = reactive({ TargetKind: 'Duty', TargetCode: '', GroupNo: 1 });

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const data = await listConstraints();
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
  form.RuleType = 'Ssd';
  form.ViolationMode = 'Deny';
  form.MaxCount = 1;
  item.TargetCode = '';
  dlg.value = true;
}

async function save() {
  saving.value = true;
  try {
    await createConstraint({
      ...form,
      Items: [{ GroupNo: 1, TargetKind: item.TargetKind, TargetCode: item.TargetCode }]
    });
    ElMessage.success('已创建');
    dlg.value = false;
    await load();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    saving.value = false;
  }
}

async function toggle(row: ConstraintRuleRow) {
  if (!row.Id) return;
  await setConstraintStatus(row.Id, row.Status === 'Active' ? 'Disabled' : 'Active');
  await load();
}

async function remove(row: ConstraintRuleRow) {
  if (!row.Id) return;
  await deleteConstraint(row.Id);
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
