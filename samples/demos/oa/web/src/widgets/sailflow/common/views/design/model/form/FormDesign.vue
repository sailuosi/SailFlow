<template>
  <el-form ref="formRef" :model="model" :rules="rules" label-width="120px" class="sf-edit-form">
    <el-form-item label="表单类型" prop="formType">
      <el-radio-group v-model="model.formType">
        <el-radio :value="FORM_TYPE_NORMAL">流程表单</el-radio>
        <el-radio :value="FORM_TYPE_CUSTOM">业务表单</el-radio>
      </el-radio-group>
    </el-form-item>
    <el-form-item v-if="model.formType === FORM_TYPE_NORMAL" label="流程表单" prop="formId">
      <el-select v-model="model.formId" clearable filterable placeholder="请选择表单" style="width: 100%">
        <el-option
          v-for="f in formList"
          :key="String(f.id)"
          :label="String(f.name)"
          :value="String(f.id)"
        />
      </el-select>
      <div class="sf-edit-form__hint">
        表单在「流程表单」维护；发起时会按绑定自动带出
        <el-button link type="primary" @click="goForms">去维护</el-button>
      </div>
    </el-form-item>
    <el-form-item
      v-if="model.formType === FORM_TYPE_CUSTOM"
      label="表单提交路由"
      prop="formCustomCreatePath"
    >
      <el-input v-model="model.formCustomCreatePath" placeholder="例如 /oa/timeoff/create" />
    </el-form-item>

    <div class="sf-form-bind">
      <div class="sf-form-bind__title">办理表单绑定</div>
      <div class="sf-edit-form__hint sf-form-bind__hint">
        统一「展示目标」：类型 + 地址（类菜单）。保存进 FormBindJson，发布后办理壳按此挂载。未配时回落 BizChannel 注册表。
      </div>

      <el-form-item label="展示类型">
        <el-select v-model="model.formBind.viewType" style="width: 220px">
          <el-option label="组件 component" value="component" />
          <el-option label="路由 route" value="route" />
          <el-option label="外链 url" value="url" />
          <el-option label="原生 native" value="native" />
        </el-select>
      </el-form-item>
      <el-form-item label="展示地址" prop="formBindView">
        <el-input
          v-model="model.formBind.view"
          :placeholder="viewPlaceholder"
          clearable
        />
        <div class="sf-edit-form__hint">
          component 例：widgets/officeman/views/crm/deal/Page/Biz_Sa_CrmDealHandle.vue；
          route 例：/oa/timeoff/detail?id={bizPk}&amp;pi={pi}&amp;taskId={taskId}
        </div>
      </el-form-item>
      <el-form-item label="默认 mode">
        <el-select v-model="model.formBind.mode" clearable placeholder="不指定" style="width: 220px">
          <el-option label="edit 可编" value="edit" />
          <el-option label="view 只读" value="view" />
          <el-option label="summary 汇总" value="summary" />
        </el-select>
      </el-form-item>

      <div class="sf-form-bind__nodes-head">
        <span>端覆盖（clients）</span>
        <el-button
          size="small"
          type="primary"
          link
          :disabled="hasClient('app')"
          @click="addClientRow('app')"
        >
          添加 APP
        </el-button>
        <el-button
          size="small"
          type="primary"
          link
          :disabled="hasClient('pad')"
          @click="addClientRow('pad')"
        >
          添加 Pad
        </el-button>
        <el-button
          size="small"
          type="primary"
          link
          :disabled="hasClient('default')"
          @click="addClientRow('default')"
        >
          添加 default
        </el-button>
      </div>
      <el-table
        :data="model.formBind.clients"
        size="small"
        border
        empty-text="无端覆盖（各端用上方默认；Pad 未配时回落 PC）"
        class="sf-form-bind__clients"
      >
        <el-table-column label="端" width="100">
          <template #default="{ row }">
            <el-tag size="small" effect="plain">{{ row.client }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="类型" width="130">
          <template #default="{ row }">
            <el-select v-model="row.viewType" clearable placeholder="继承">
              <el-option label="component" value="component" />
              <el-option label="route" value="route" />
              <el-option label="url" value="url" />
              <el-option label="native" value="native" />
            </el-select>
          </template>
        </el-table-column>
        <el-table-column label="地址 view" min-width="200">
          <template #default="{ row }">
            <el-input
              v-model="row.view"
              :placeholder="row.client === 'app' ? '/m/…?id={bizPk}&taskId={taskId}' : '空=继承'"
              clearable
            />
          </template>
        </el-table-column>
        <el-table-column label="mode" width="120">
          <template #default="{ row }">
            <el-select v-model="row.mode" clearable placeholder="继承">
              <el-option label="edit" value="edit" />
              <el-option label="view" value="view" />
              <el-option label="summary" value="summary" />
            </el-select>
          </template>
        </el-table-column>
        <el-table-column label="" width="64" align="center">
          <template #default="{ $index }">
            <el-button link type="danger" @click="model.formBind.clients.splice($index, 1)">删</el-button>
          </template>
        </el-table-column>
      </el-table>

      <div class="sf-form-bind__nodes-head">
        <span>节点覆盖</span>
        <el-button
          size="small"
          type="primary"
          link
          :disabled="!activityOptions.length"
          @click="addNodeRow"
        >
          添加节点
        </el-button>
      </div>
      <el-table :data="model.formBind.nodes" size="small" border empty-text="无节点覆盖（全流程用上方默认）">
        <el-table-column label="节点" min-width="200">
          <template #default="{ row }">
            <el-select
              v-model="row.activityKey"
              filterable
              clearable
              placeholder="选择用户任务"
              style="width: 100%"
              :disabled="!activityOptions.length && !row.activityKey"
            >
              <el-option
                v-for="opt in optionsForRow(row.activityKey)"
                :key="opt.key"
                :label="formatFormBindActivityLabel(opt)"
                :value="opt.key"
                :disabled="isActivityTaken(opt.key, row.activityKey)"
              />
            </el-select>
          </template>
        </el-table-column>
        <el-table-column label="类型" width="130">
          <template #default="{ row }">
            <el-select v-model="row.viewType" clearable placeholder="继承">
              <el-option label="component" value="component" />
              <el-option label="route" value="route" />
              <el-option label="url" value="url" />
              <el-option label="native" value="native" />
            </el-select>
          </template>
        </el-table-column>
        <el-table-column label="地址 view" min-width="180">
          <template #default="{ row }">
            <el-input v-model="row.view" placeholder="空=继承流程默认" clearable />
          </template>
        </el-table-column>
        <el-table-column label="mode" width="120">
          <template #default="{ row }">
            <el-select v-model="row.mode" clearable placeholder="继承">
              <el-option label="edit" value="edit" />
              <el-option label="view" value="view" />
              <el-option label="summary" value="summary" />
            </el-select>
          </template>
        </el-table-column>
        <el-table-column label="" width="64" align="center">
          <template #default="{ $index }">
            <el-button link type="danger" @click="model.formBind.nodes.splice($index, 1)">删</el-button>
          </template>
        </el-table-column>
      </el-table>
      <div v-if="!model.processId" class="sf-edit-form__hint">
        新建流程请先保存基本信息后再选节点
      </div>
      <div v-else-if="activitiesLoading" class="sf-edit-form__hint">正在加载流程节点…</div>
      <div v-else-if="!activityOptions.length" class="sf-edit-form__hint">
        请先完成流程设计后再选节点
      </div>
    </div>

    <div
      v-if="model.formType === FORM_TYPE_NORMAL && model.formId && preview.rule.length"
      class="sf-form-preview"
    >
      <div class="sf-form-preview__title">表单预览</div>
      <form-create
        v-model="preview.formData"
        :rule="preview.rule"
        :option="preview.option"
      />
    </div>
  </el-form>
</template>

<script setup lang="ts">
import { computed, reactive, ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import type { FormInstance, FormRules } from 'element-plus';
import { getForm } from '@sail/api/form';
import { queryProcessFile } from '@sail/api/process';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import { setConfAndFields2 } from '@sail/utils/formCreate';
import { assertFormBindPcResolvable } from '@sail/form-bind/formBindModel';
import {
  formatFormBindActivityLabel,
  listFormBindActivitiesFromXml,
  type FormBindActivityOption
} from '@sail/form-bind/listFormBindActivities';
import {
  FORM_TYPE_CUSTOM,
  FORM_TYPE_NORMAL,
  type ProcessEditFormModel
} from './types';

defineOptions({ name: 'SailProcessFormDesign' });

defineProps<{
  formList: Array<{ id: string; name: string }>;
}>();

const model = defineModel<ProcessEditFormModel>({ required: true });
const router = useRouter();
const formRef = ref<FormInstance>();
const preview = reactive({
  formData: {} as Record<string, unknown>,
  rule: [] as any[],
  option: { submitBtn: false, resetBtn: false } as Record<string, unknown>
});
const activityOptions = ref<FormBindActivityOption[]>([]);
const activitiesLoading = ref(false);

const viewPlaceholder = computed(() => {
  const t = model.value.formBind?.viewType || 'component';
  if (t === 'route') return '例如 /oa/timeoff/detail?id={bizPk}&pi={pi}&taskId={taskId}';
  if (t === 'url') return '例如 https://… 或同域绝对路径';
  if (t === 'native') return '例如原生路由名 TimeOffTask';
  return '例如 widgets/officeman/views/crm/deal/Page/Biz_Sa_CrmDealHandle.vue';
});

const rules: FormRules = {
  formType: [{ required: true, message: '表单类型不能为空', trigger: 'change' }],
  formId: [{ required: true, message: '流程表单不能为空', trigger: 'change' }],
  formCustomCreatePath: [{ required: true, message: '表单提交路由不能为空', trigger: 'blur' }]
};

function hasClient(key: string) {
  return (model.value.formBind?.clients || []).some(
    (c) => String(c.client || '').toLowerCase() === key
  );
}

function addClientRow(client: 'app' | 'pad' | 'default') {
  if (!model.value.formBind || hasClient(client)) return;
  model.value.formBind.clients.push({
    client,
    viewType: client === 'app' ? 'route' : '',
    view: '',
    mode: ''
  });
}

function isActivityTaken(key: string, currentKey: string) {
  const k = String(key || '').trim().toLowerCase();
  if (!k) return false;
  const cur = String(currentKey || '').trim().toLowerCase();
  return (model.value.formBind?.nodes || []).some((n) => {
    const nk = String(n.activityKey || '').trim().toLowerCase();
    return nk === k && nk !== cur;
  });
}

function optionsForRow(currentKey: string): FormBindActivityOption[] {
  const list = [...activityOptions.value];
  const key = String(currentKey || '').trim();
  if (!key) return list;
  const hit = list.some((o) => o.key === key);
  if (!hit) {
    list.unshift({ key, id: key, label: `${key}（已不在流程图）` });
  }
  return list;
}

async function loadActivityOptions() {
  const processId = String(model.value.processId || '').trim();
  const version = String(model.value.version || '1').trim() || '1';
  activityOptions.value = [];
  if (!processId) return;
  activitiesLoading.value = true;
  try {
    const data = await queryProcessFile({ ProcessId: processId, Version: version });
    const r = unpackSailResult<Record<string, unknown>>(data);
    const entity = r.entity || {};
    const xml = String(pickField(entity, 'XmlContent', 'xmlContent') || '');
    activityOptions.value = listFormBindActivitiesFromXml(xml);
  } catch {
    activityOptions.value = [];
  } finally {
    activitiesLoading.value = false;
  }
}

watch(
  () => [model.value.processId, model.value.version, model.value.hasBpmn] as const,
  () => {
    void loadActivityOptions();
  },
  { immediate: true }
);

watch(
  () => [model.value.formId, model.value.formType] as const,
  async ([formId, formType]) => {
    if (!formId || formType !== FORM_TYPE_NORMAL) {
      preview.rule = [];
      return;
    }
    try {
      const data = await getForm(formId);
      const r = unpackSailResult<Record<string, unknown>>(data);
      const entity = r.entity || {};
      const conf = String(pickField(entity, 'Conf', 'conf') || '{}');
      const fields = pickField(entity, 'FieldsJson', 'fieldsJson') || '[]';
      setConfAndFields2(preview, conf, fields as any);
      preview.rule.forEach((item: any) => {
        item.props = { ...item.props, disabled: true };
      });
      preview.option = { ...preview.option, submitBtn: false, resetBtn: false };
    } catch {
      preview.rule = [];
    }
  },
  { immediate: true }
);

function addNodeRow() {
  if (!model.value.formBind || !activityOptions.value.length) return;
  model.value.formBind.nodes.push({
    activityKey: '',
    viewType: '',
    view: '',
    mode: ''
  });
}

function goForms() {
  router.push('/sail/forms');
}

async function validate() {
  assertFormBindPcResolvable(model.value.formBind);
  if (model.value.formType === FORM_TYPE_NORMAL) {
    await formRef.value?.validate();
    return;
  }
  // 业务表单：提交路由必填；办理绑定有 view 即可（可空走注册表）
  await formRef.value?.validateField('formCustomCreatePath').catch(() => {
    throw new Error('请填写表单提交路由');
  });
}

defineExpose({ validate, reloadActivities: loadActivityOptions });
</script>

<style scoped>
.sf-edit-form {
  margin-top: 12px;
}
.sf-edit-form__hint {
  margin-top: 4px;
  color: #909399;
  font-size: 12px;
}
.sf-form-bind {
  margin-top: 8px;
  margin-bottom: 16px;
  padding: 12px 12px 16px;
  border: 1px solid #ebeef5;
  border-radius: 6px;
  background: #fcfcfd;
}
.sf-form-bind__title {
  font-weight: 600;
  margin-bottom: 4px;
  padding-left: 8px;
  border-left: 3px solid #3473ff;
}
.sf-form-bind__hint {
  margin-bottom: 12px;
}
.sf-form-bind__nodes-head {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
  margin: 12px 0 8px;
  font-weight: 500;
}
.sf-form-bind__nodes-head > span {
  margin-right: auto;
}
.sf-form-bind__clients {
  margin-bottom: 8px;
}
.sf-form-preview {
  margin-top: 24px;
  padding: 16px;
  border: 1px solid #ebeef5;
  border-radius: 6px;
  background: #fafafa;
}
.sf-form-preview__title {
  font-weight: 600;
  margin-bottom: 12px;
  padding-left: 8px;
  border-left: 3px solid #3473ff;
}
</style>
