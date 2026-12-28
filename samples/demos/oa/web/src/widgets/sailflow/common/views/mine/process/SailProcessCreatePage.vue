<template>
  <formcard title="发起流程" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-button @click="router.push('/sail/forms')">表单设计</el-button>
        <el-button @click="router.push('/sail/task-todo')">返回待办</el-button>
        <el-button :loading="loadingList" @click="refreshAll">刷新</el-button>
      </div>
    </template>
    <div class="sf-create-body">
      <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-create-alert" />
      <div class="sf-create-layout">
        <div class="sf-create-main">
          <!-- 元数据表单：与 SailFormRender 拆开，禁止套进 form-create 的 ElForm -->
          <section class="sf-create-sec">
            <header class="sf-create-sec__head">
              <em>1</em>
              <span>选择流程</span>
            </header>
            <div class="sf-create-sec__body">
              <el-form label-position="top" @submit.prevent>
                <el-form-item label="流程定义" required>
                  <el-select
                    v-model="selectedKey"
                    filterable
                    placeholder="选择流程"
                    style="width: 100%"
                    @change="onSelectProcess"
                  >
                    <el-option
                      v-for="p in processes"
                      :key="procKey(p)"
                      :label="procLabel(p)"
                      :value="procKey(p)"
                    />
                  </el-select>
                </el-form-item>
                <div class="sf-create-meta-row">
                  <el-form-item label="应用名称">
                    <el-input v-model="appName" placeholder="默认用流程名称" />
                  </el-form-item>
                  <el-form-item label="业务单号">
                    <el-input v-model="appInstanceId" placeholder="留空则自动生成" />
                  </el-form-item>
                </div>
                <el-form-item label="动态表单">
                  <el-select
                    v-model="selectedFormId"
                    clearable
                    filterable
                    placeholder="可选：绑定 form-create 表单"
                    style="width: 100%"
                    @change="onSelectForm"
                  >
                    <el-option
                      v-for="f in forms"
                      :key="String(field(f, 'FormId', 'formId'))"
                      :label="String(field(f, 'FormName', 'formName'))"
                      :value="String(field(f, 'FormId', 'formId'))"
                    />
                  </el-select>
                </el-form-item>
              </el-form>
              <p v-if="selectedFormId && formTitle" class="sf-create-bind-hint">
                已自动绑定表单：{{ formTitle }}
              </p>
              <el-collapse class="sf-create-resolve">
                <el-collapse-item title="按业务标识 / 单位解析流程" name="resolve">
                  <el-form label-position="top" @submit.prevent>
                    <el-form-item label="业务标识">
                      <el-input
                        v-model="businessType"
                        clearable
                        placeholder="如 leave；填写后按单位解析生效定义"
                      />
                    </el-form-item>
                    <el-form-item label="办理单位">
                      <div class="sf-create-resolve-row">
                        <el-input v-model="startUnitId" clearable placeholder="单位 Id（Resolve 用）" />
                        <el-button
                          :disabled="!businessType"
                          :loading="resolving"
                          @click="resolveByBusiness"
                        >
                          解析生效流程
                        </el-button>
                      </div>
                      <span v-if="resolveHint" class="sf-resolve-hint">{{ resolveHint }}</span>
                    </el-form-item>
                  </el-form>
                </el-collapse-item>
              </el-collapse>
            </div>
          </section>

          <section v-if="selectedFormId" class="sf-create-sec">
            <header class="sf-create-sec__head">
              <em>2</em>
              <span>填写表单{{ formTitle ? ` · ${formTitle}` : '' }}</span>
            </header>
            <div class="sf-create-sec__body">
              <SailFormRender
                ref="formRef"
                v-model="formValues"
                :conf="formConf"
                :fields-json="formFieldsJson"
              />
            </div>
          </section>

          <section v-if="fissionEnabled" class="sf-create-sec">
            <header class="sf-create-sec__head">
              <em>{{ selectedFormId ? 3 : 2 }}</em>
              <span>裂变明细{{ fissionRequired ? '（必填）' : '' }}</span>
            </header>
            <div class="sf-create-sec__body">
              <div class="sf-create-fission-toolbar">
                <el-button size="small" @click="addFissionRow">加一行</el-button>
                <el-button size="small" @click="fillFissionRows(50)">生成 50 条</el-button>
              </div>
              <el-table :data="fissionItems" size="small" border>
                <el-table-column label="行主键" min-width="140">
                  <template #default="{ row }">
                    <el-input v-model="row.ItemBizPK" placeholder="ItemBizPK" />
                  </template>
                </el-table-column>
                <el-table-column label="标题" min-width="160">
                  <template #default="{ row }">
                    <el-input v-model="row.Title" placeholder="标题" />
                  </template>
                </el-table-column>
                <el-table-column width="70">
                  <template #default="{ $index }">
                    <el-button link type="danger" @click="fissionItems.splice($index, 1)">删</el-button>
                  </template>
                </el-table-column>
              </el-table>
            </div>
          </section>
        </div>

        <aside class="sf-create-side">
          <section class="sf-create-sec">
            <header class="sf-create-sec__head">
              <em>{{ selectedFormId || fissionEnabled ? 4 : 3 }}</em>
              <span>发起设置</span>
            </header>
            <div class="sf-create-sec__body">
              <p v-if="!selected" class="sf-create-side-hint">请先选择流程</p>
              <SailStartLaunchPanel
                v-else
                ref="launchRef"
                :process-id="String(pickField(selected, 'ProcessId', 'processId') || '')"
                :version="String(pickField(selected, 'Version', 'version') || '1')"
                :conditions="launchConditions"
                v-model:start-unit-id="startUnitId"
                v-model:start-unit-code="startUnitCode"
                v-model:start-unit-name="startUnitName"
                :hide-submit="false"
                submit-label="提交发起"
                label-position="top"
                @submit="onLaunchSubmit"
              />
            </div>
          </section>
        </aside>
      </div>
    </div>
  </formcard>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import formcard from '@/ui/panels/formcard.vue';
import { getProcessListSimple } from '@sail/api/process';
import { getProcessEdit } from '@sail/api/processEdit';
import { getForm, getFormList } from '@sail/api/form';
import { startProcess } from '@sail/api/runtime';
import { resolveStartDefinition } from '@sail/api/unitScope';
import { useSailCurrentUser } from '@sail-dialect/adapters/currentUser';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import { formValuesToConditions } from '@sail/utils/formCreate';
import SailFormRender from '@sail/components/handle/SailFormRender.vue';
import SailStartLaunchPanel from '@sail/components/start/SailStartLaunchPanel.vue';

defineOptions({ name: 'SailProcessCreatePage' });

const route = useRoute();
const router = useRouter();
const { userId, userName } = useSailCurrentUser();
const loadingList = ref(false);
const businessType = ref('');
const resolving = ref(false);
const resolveHint = ref('');
const err = ref('');
const processes = ref<Record<string, unknown>[]>([]);
const forms = ref<Record<string, unknown>[]>([]);
const selectedKey = ref('');
const selected = ref<Record<string, unknown> | null>(null);
const launchRef = ref<InstanceType<typeof SailStartLaunchPanel> | null>(null);
const appName = ref('');
const appInstanceId = ref('');
const selectedFormId = ref('');
const formConf = ref('');
const formFieldsJson = ref('');
const formTitle = ref('');
const formValues = ref<Record<string, unknown>>({});
const formRef = ref<InstanceType<typeof SailFormRender> | null>(null);
const startUnitId = ref('');
const startUnitCode = ref('');
const startUnitName = ref('');
const fissionEnabled = ref(false);
const fissionRequired = ref(false);
const fissionItems = ref<Array<{ ItemBizPK: string; Title: string }>>([]);

function addFissionRow() {
  const n = fissionItems.value.length + 1;
  fissionItems.value.push({ ItemBizPK: `L${n}`, Title: `行${n}` });
}

function fillFissionRows(count: number) {
  fissionItems.value = Array.from({ length: count }, (_, i) => ({
    ItemBizPK: `L${i + 1}`,
    Title: `行${i + 1}`
  }));
}

function parseFissionExtra(extraJson: unknown) {
  fissionEnabled.value = false;
  fissionRequired.value = false;
  fissionItems.value = [];
  let extra: Record<string, unknown> = {};
  if (typeof extraJson === 'string' && extraJson.trim()) {
    try {
      extra = JSON.parse(extraJson);
    } catch {
      extra = {};
    }
  } else if (extraJson && typeof extraJson === 'object') {
    extra = extraJson as Record<string, unknown>;
  }
  fissionEnabled.value = extra.fissionEnabled === true || extra.FissionEnabled === true;
  fissionRequired.value =
    fissionEnabled.value && (extra.fissionRequired === true || extra.FissionRequired === true);
}

const launchConditions = computed(() => formValuesToConditions(formValues.value));

function field(row: Record<string, unknown>, ...keys: string[]) {
  return pickField(row, ...keys) ?? '';
}
function procKey(p: Record<string, unknown>) {
  return `${pickField(p, 'ProcessId', 'processId')}@${pickField(p, 'Version', 'version') || '1'}`;
}
function procLabel(p: Record<string, unknown>) {
  const name = pickField(p, 'ProcessName', 'processName') || pickField(p, 'ProcessCode', 'processCode');
  return `${name} (v${pickField(p, 'Version', 'version') || '1'})`;
}

async function onSelectProcess() {
  selected.value = processes.value.find(p => procKey(p) === selectedKey.value) || null;
  selectedFormId.value = '';
  formValues.value = {};
  formConf.value = '';
  formFieldsJson.value = '';
  formTitle.value = '';
  parseFissionExtra(null);
  if (!selected.value) return;
  appName.value = String(
    pickField(selected.value, 'ProcessName', 'processName') ||
      pickField(selected.value, 'ProcessCode', 'processCode') ||
      ''
  );
  const pid = String(pickField(selected.value, 'ProcessId', 'processId') || '');
  const ver = String(pickField(selected.value, 'Version', 'version') || '1');
  // 自动带出流程编辑「表单设计」绑定
  try {
    if (!pid) return;
    const data = await getProcessEdit({ ProcessId: pid, Version: ver });
    const r = unpackSailResult<Record<string, unknown>>(data);
    const meta = (pickField(r.entity, 'Meta', 'meta') || {}) as Record<string, unknown>;
    parseFissionExtra(pickField(meta, 'ExtraJson', 'extraJson'));
    const visible = pickField(meta, 'Visible', 'visible');
    if (visible === 0 || visible === '0' || visible === false) {
      ElMessage.warning('该流程已设为不可见，仍可管理员发起');
    }
    const formType = Number(pickField(meta, 'FormType', 'formType') ?? 10);
    const formId = String(pickField(meta, 'FormId', 'formId') || '');
    const customPath = String(pickField(meta, 'FormCustomCreatePath', 'formCustomCreatePath') || '');
    if (formType === 20 && customPath) {
      const path = customPath.startsWith('/') ? customPath : `/${customPath}`;
      ElMessage.success(`跳转业务发起页：${path}`);
      router.push({
        path,
        query: { processId: pid, version: ver, businessType: String(pickField(meta, 'BusinessType', 'businessType') || '') }
      });
      return;
    }
    if (formId && formId !== '00000000-0000-0000-0000-000000000000') {
      selectedFormId.value = formId;
      await onSelectForm();
    }
  } catch {
    /* 无元数据时保持手动选表单 */
  }
}

async function onSelectForm() {
  formValues.value = {};
  formConf.value = '';
  formFieldsJson.value = '';
  formTitle.value = '';
  if (!selectedFormId.value) return;
  try {
    const data = await getForm(selectedFormId.value);
    const r = unpackSailResult<Record<string, unknown>>(data);
    if ((data?.Status ?? data?.status) === -1) {
      ElMessage.error(r.message || '加载表单失败');
      return;
    }
    const entity = r.entity || {};
    formConf.value = String(pickField(entity, 'Conf', 'conf') || '{}');
    formFieldsJson.value = String(pickField(entity, 'FieldsJson', 'fieldsJson') || '[]');
    formTitle.value = String(pickField(entity, 'FormName', 'formName') || '');
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  }
}

async function resolveByBusiness() {
  if (!businessType.value.trim()) return;
  resolving.value = true;
  resolveHint.value = '';
  try {
    const raw = await resolveStartDefinition({
      BusinessType: businessType.value.trim(),
      UnitId: startUnitId.value.trim() || undefined
    });
    const data = unpackSailResult(raw);
    if ((data as { Status?: number })?.Status === -1) {
      resolveHint.value = (data as { Message?: string })?.Message || '解析失败';
      return;
    }
    const entity = (pickField(data, 'Entity', 'entity') || data) as Record<string, unknown>;
    const pid = String(pickField(entity, 'ProcessId', 'processId') || '');
    const ver = String(pickField(entity, 'Version', 'version') || '1');
    const source = String(pickField(entity, 'Source', 'source') || '');
    resolveHint.value = `生效：${source} ${pid}@${ver}`;
    selectedKey.value = `${pid}@${ver}`;
    await onSelectProcess();
  } catch (e: unknown) {
    resolveHint.value = e instanceof Error ? e.message : String(e);
  } finally {
    resolving.value = false;
  }
}

async function loadProcesses() {
  const data = await getProcessListSimple();
  const r = unpackSailResult<Record<string, unknown>[]>(data);
  if ((data?.Status ?? data?.status) === -1) throw new Error(r.message || '加载流程失败');
  processes.value = Array.isArray(r.entity) ? r.entity : [];
}

async function loadForms() {
  const data = await getFormList();
  const r = unpackSailResult<Record<string, unknown>[]>(data);
  if ((data?.Status ?? data?.status) === -1) {
    forms.value = [];
    return;
  }
  forms.value = Array.isArray(r.entity) ? r.entity : [];
}

async function refreshAll() {
  loadingList.value = true;
  err.value = '';
  try {
    await Promise.all([loadProcesses(), loadForms()]);
    // 发起大厅深链：仅预选，不改本页其它交互（S1b / D3）
    const qPid = String(route.query.processId || '').trim();
    if (qPid) {
      const qVer = String(route.query.version || '1').trim() || '1';
      const hit =
        processes.value.find(p => procKey(p) === `${qPid}@${qVer}`) ||
        processes.value.find(p => String(pickField(p, 'ProcessId', 'processId')) === qPid);
      if (hit) {
        selectedKey.value = procKey(hit);
        const qUnit = String(route.query.unitId || '').trim();
        if (qUnit) startUnitId.value = qUnit;
        await onSelectProcess();
      }
    }
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loadingList.value = false;
  }
}

async function onLaunchSubmit(launch: Record<string, unknown>) {
  if (!selected.value) return;
  err.value = '';
  try {
    if (selectedFormId.value && formRef.value) {
      try {
        await formRef.value.validate();
      } catch {
        ElMessage.warning('请完善表单');
        return;
      }
    }
    const processId = String(pickField(selected.value, 'ProcessId', 'processId') || '');
    const version = String(pickField(selected.value, 'Version', 'version') || '1');
    const instanceId = appInstanceId.value.trim() || `APP-${Date.now()}`;
    const rawForm =
      (formRef.value?.getValue?.() as Record<string, unknown> | undefined) || formValues.value;
    formValues.value = rawForm || {};
    const conditions = formValuesToConditions(rawForm);
    const channel = appName.value || 'Sailflow';
    const items = fissionItems.value
      .map(r => ({
        ItemBizPK: String(r.ItemBizPK || '').trim(),
        Title: String(r.Title || '').trim()
      }))
      .filter(r => r.ItemBizPK);
    if (fissionRequired.value && items.length === 0) {
      ElMessage.warning('该流程发起必须纳入明细列表');
      return;
    }
    if (items.length > 200) {
      ElMessage.warning('单批明细不能超过 200 条');
      return;
    }
    const payload: Parameters<typeof startProcess>[0] = {
      UserId: userId.value,
      UserName: userName.value,
      ProcessId: processId,
      Version: version,
      BizChannel: channel,
      BizPK: instanceId,
      BizCode: selectedFormId.value || undefined,
      Conditions: conditions,
      ...(fissionEnabled.value && items.length
        ? { FissionItems: items, FissionRequired: fissionRequired.value }
        : {}),
      ...launch
    };
    const data = await startProcess(payload);
    const r = unpackSailResult(data);
    if ((data?.Status ?? data?.status) === -1) {
      err.value = r.message || '发起失败';
      ElMessage.error(err.value);
      return;
    }
    const extra = (r.extra || {}) as Record<string, unknown>;
    const piId = String(
      r.newId || pickField(extra, 'processInstanceId', 'ProcessInstanceId') || ''
    );
    if (piId && launchRef.value?.persistPreselect) {
      try {
        await launchRef.value.persistPreselect(piId);
      } catch (pe: unknown) {
        ElMessage.warning(
          pe instanceof Error
            ? `流程已发起，但预选写入失败：${pe.message}`
            : '流程已发起，但预选写入失败'
        );
      }
    }
    ElMessage.success(r.message || '发起成功');
    router.push({ path: '/sail/task-todo' });
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
    ElMessage.error(err.value);
  }
}

onMounted(refreshAll);
</script>

<style scoped>
.sf-formcard-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  flex-wrap: wrap;
}
.sf-create-body {
  padding: 16px;
  height: 100%;
  overflow: auto;
  box-sizing: border-box;
}
.sf-create-alert {
  margin-bottom: 12px;
}
.sf-resolve-hint {
  display: block;
  margin-top: 6px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-create-layout {
  display: flex;
  align-items: flex-start;
  gap: 16px;
}
.sf-create-main {
  flex: 1 1 auto;
  min-width: 0;
}
.sf-create-fission-toolbar {
  display: flex;
  gap: 8px;
  margin-bottom: 8px;
}
.sf-create-side {
  flex: 0 0 400px;
  width: 400px;
  position: sticky;
  top: 0;
  max-height: calc(100vh - 168px);
  overflow: auto;
}
.sf-create-sec {
  margin-bottom: 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
  background: var(--el-bg-color);
  overflow: hidden;
}
.sf-create-sec__head {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 10px 14px;
  background: var(--el-fill-color-light);
  border-bottom: 1px solid var(--el-border-color-lighter);
  font-weight: 600;
}
.sf-create-sec__head em {
  font-style: normal;
  width: 20px;
  height: 20px;
  border-radius: 50%;
  background: var(--el-color-primary);
  color: #fff;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 12px;
}
.sf-create-sec__body {
  padding: 14px;
}
.sf-create-meta-row {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 12px;
}
.sf-create-bind-hint,
.sf-create-side-hint {
  margin: -4px 0 10px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-create-side-hint {
  margin: 0;
}
.sf-create-resolve {
  border: 1px dashed var(--el-border-color);
  border-radius: 8px;
  padding: 0 10px;
}
.sf-create-resolve :deep(.el-collapse-item__header),
.sf-create-resolve :deep(.el-collapse-item__wrap) {
  border-bottom: 0;
  background: transparent;
}
.sf-create-resolve-row {
  display: flex;
  gap: 8px;
  width: 100%;
}
.sf-create-resolve-row .el-input {
  flex: 1;
}
@media (max-width: 960px) {
  .sf-create-layout {
    flex-direction: column;
  }
  .sf-create-side {
    width: 100%;
    flex-basis: auto;
    position: static;
    max-height: none;
  }
  .sf-create-meta-row {
    grid-template-columns: 1fr;
  }
}
</style>
