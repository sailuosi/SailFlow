<template>
  <div class="biz-page">
    <header class="biz-page__bar">
      <div class="biz-page__title">字段安全</div>
      <div class="biz-page__actions">
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="openCreate">新建规则</el-button>
      </div>
    </header>
    <main class="biz-page__main">
      <el-alert title="平台规则管业务 API 投影；办理壳 fieldsPermission 不变。样例实体：identity.user / crm.account。" type="info" show-icon :closable="false" class="biz-page__alert" />
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="biz-page__alert" />
      <el-table v-loading="loading" :data="rows" stripe border empty-text="暂无规则">
        <el-table-column prop="EntityCode" label="实体" min-width="120" />
        <el-table-column prop="FieldName" label="字段" width="120" />
        <el-table-column prop="TargetKind" label="目标" width="90" />
        <el-table-column prop="TargetCode" label="目标码" min-width="100" />
        <el-table-column prop="ReadStrategy" label="读策略" width="110" />
        <el-table-column label="可写" width="70">
          <template #default="{ row }">{{ row.Writable ? '是' : '否' }}</template>
        </el-table-column>
        <el-table-column label="操作" width="100" fixed="right">
          <template #default="{ row }">
            <el-button link type="danger" @click="remove(row)">删</el-button>
          </template>
        </el-table-column>
      </el-table>
    </main>

    <el-dialog v-model="dlg" title="新建字段规则" width="520px">
      <el-form label-width="100px">
        <el-form-item label="实体">
          <el-select v-model="form.EntityCode" @change="onEntity">
            <el-option v-for="e in entities" :key="e.Code" :label="e.Code" :value="e.Code" />
          </el-select>
        </el-form-item>
        <el-form-item label="字段">
          <el-select v-model="form.FieldName">
            <el-option v-for="f in fields" :key="f" :label="f" :value="f" />
          </el-select>
        </el-form-item>
        <el-form-item label="目标类型">
          <el-select v-model="form.TargetKind">
            <el-option label="User" value="User" />
            <el-option label="Duty" value="Duty" />
            <el-option label="PostType" value="PostType" />
          </el-select>
        </el-form-item>
        <el-form-item label="目标Id"><el-input v-model="form.TargetId" placeholder="User Guid（目标为 User 时）" /></el-form-item>
        <el-form-item label="目标码"><el-input v-model="form.TargetCode" /></el-form-item>
        <el-form-item label="读策略">
          <el-select v-model="form.ReadStrategy">
            <el-option v-for="s in strategies" :key="s" :label="s" :value="s" />
          </el-select>
        </el-form-item>
        <el-form-item label="可写"><el-switch v-model="form.Writable" /></el-form-item>
        <el-form-item v-if="form.ReadStrategy === 'Redact'" label="替换文本"><el-input v-model="form.RedactText" /></el-form-item>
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
  createFieldRule,
  deleteFieldRule,
  listFieldEntities,
  listFieldRules,
  type FieldSecurityRow
} from '@/service/api/oa-access';

defineOptions({ name: 'AccessFieldsPage' });

const strategies = ['None', 'Hidden', 'FullMask', 'PartialMask', 'Hash', 'Redact'];
const loading = ref(false);
const saving = ref(false);
const err = ref('');
const rows = ref<FieldSecurityRow[]>([]);
const entities = ref<{ Code: string; Fields: string[] }[]>([]);
const fields = ref<string[]>([]);
const dlg = ref(false);
const form = reactive<FieldSecurityRow>({
  TargetKind: 'User',
  EntityCode: 'identity.user',
  FieldName: 'Phone',
  ReadStrategy: 'FullMask',
  Writable: false,
  RedactText: '***'
});

async function load() {
  loading.value = true;
  err.value = '';
  try {
    const [r, e] = await Promise.all([listFieldRules(), listFieldEntities()]);
    rows.value = Array.isArray(r) ? r : [];
    entities.value = Array.isArray(e) ? e : [];
  } catch (ex: unknown) {
    err.value = ex instanceof Error ? ex.message : String(ex);
  } finally {
    loading.value = false;
  }
}

function openCreate() {
  onEntity(form.EntityCode);
  dlg.value = true;
}

function onEntity(code: string) {
  form.EntityCode = code;
  const ent = entities.value.find(x => x.Code === code);
  fields.value = ent?.Fields ?? [];
  if (fields.value.length && !fields.value.includes(form.FieldName))
    form.FieldName = fields.value[0];
}

async function save() {
  saving.value = true;
  try {
    const payload = {
      ...form,
      TargetId: form.TargetId ? form.TargetId : undefined
    };
    await createFieldRule(payload as any);
    ElMessage.success('已创建');
    dlg.value = false;
    await load();
  } catch (ex: unknown) {
    ElMessage.error(ex instanceof Error ? ex.message : String(ex));
  } finally {
    saving.value = false;
  }
}

async function remove(row: FieldSecurityRow) {
  if (!row.Id) return;
  await deleteFieldRule(row.Id);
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
