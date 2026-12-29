<script setup lang="ts">
import { computed, ref, useSlots, watch, type Component } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import { InfoFilled } from '@element-plus/icons-vue';
import { buttonsOperation, verifyOpinionAuth, writeOpinion } from '@sail/api/runtime';
import type { OpinionWallSubmitPayload } from '@sail/components/handle/SailOpinionWall.vue';
import { useSailCurrentUser } from '@sail-dialect/adapters/currentUser';
import { pickField, unpackSailResult } from '@sail/utils/sailResult';
import { formatTime } from '@sail/utils/formatTime';
import { hurryLabel } from '@sail/utils/rowPara';
import SailFlowDebugDrawer from '@sail/components/shared/debug/SailFlowDebugDrawer.vue';
import type { SailFieldMode } from '@sail/utils/fieldModes';
import { type SailButtonSetting, isCustomButton } from '@sail/bpmn/buttonsCatalog';
import SailOperationBar from '@sail/components/handle/SailOperationBar.vue';
import SailFissionHistory from './SailFissionHistory.vue';
import SailFissionItemTable from '@sail/components/handle/SailFissionItemTable.vue';
import SailOpinionWall from '@sail/components/handle/SailOpinionWall.vue';
import SailFormRender from '@sail/components/handle/SailFormRender.vue';
import SailProcessDiagramViewer from '@sail/components/handle/SailProcessDiagramViewer.vue';
import SailProcessRecordPanel from '@sail/components/handle/SailProcessRecordPanel.vue';
import SailProcessRelationPanel from '@sail/components/handle/SailProcessRelationPanel.vue';
import { field, useSailHandleWorkbench } from '@sail/components/handle/useSailHandleWorkbench';
import HHAttachPanel from '@/components/hh-attach/HHAttachPanel.vue';
import { lookupBizFormRegistry } from '@sail/form-bind/bizFormRegistry';
import { buildBizFormPanelProps } from '@sail/form-bind/buildBizFormPanelProps';
import { resolveSailFormView } from '@sail/form-bind/resolveSailFormView';
import type { ResolvedFormBind } from '@sail/form-bind/types';

defineOptions({ name: 'SailProcessHandle' });

export type SailFormHost = { validate?: () => Promise<boolean> } | null;

const props = withDefaults(
  defineProps<{
    taskId?: string | null;
    processInstanceId?: string | null;
    formId?: string | null;
    /** 旧深链覆盖 BizPK */
    bizPkOverride?: string | null;
    isDebug?: boolean;
  }>(),
  {
    taskId: undefined,
    processInstanceId: undefined,
    formId: undefined,
    bizPkOverride: undefined,
    isDebug: false
  }
);

const emit = defineEmits<{
  done: [];
  custom: [SailButtonSetting];
}>();

const slots = useSlots();
const hasFormSlot = computed(() => Boolean(slots.form));
const router = useRouter();
const { userId, userName } = useSailCurrentUser();

const {
  loading,
  err,
  task,
  processInstance,
  nextNodes,
  previousNodes,
  isLastTask,
  isDebugMode,
  activityInstances,
  activityOpinions,
  tracks,
  processXml,
  formConf,
  formFieldsJson,
  formTitle,
  formValues,
  resolvedFormBind,
  nodePolicy,
  fieldPermissions,
  fieldModes,
  ruleSetCodes,
  aiConfigUuids,
  buttonsSetting,
  hasBackSrc,
  assigneeRole,
  consultPending,
  openParticipantCount,
  printTemplateEnable,
  printTemplate,
  fissionWorkbench,
  displaySummary,
  instructionHtml,
  signEnable,
  reasonRequire,
  opinionWall,
  opinionPolicy,
  removableAssignees,
  currentAssignees,
  opinionPolicySignFields,
  opinionAllowReply,
  opinionAllowAttachment,
  opinionRequireAuth,
  opinionWriteGroupKey,
  opinionAttitudes,
  opinionShowAttitude,
  canWriteOpinion,
  displayTitle,
  taskTips,
  taskHurry,
  canHandle,
  currentDiagramActivityId,
  attachBizId,
  currentProcessInstanceId,
  bizChannel,
  bizPk,
  processStateTag,
  canWithdraw,
  canCancel,
  canResend,
  showApproveByPolicy,
  canClose,
  canJump,
  nextNodeHint,
  starterInitial,
  load
} = useSailHandleWorkbench(() => ({
  taskId: props.taskId,
  processInstanceId: props.processInstanceId,
  formId: props.formId,
  bizPkOverride: props.bizPkOverride,
  isDebug: props.isDebug
}));

const activeTab = ref('form');
const debugDrawerVisible = ref(false);
const defaultFormRef = ref<InstanceType<typeof SailFormRender> | null>(null);
const slottedFormRef = ref<SailFormHost>(null);
const formHost = computed(() => (hasFormSlot.value ? slottedFormRef.value : defaultFormRef.value));
const opinionWallRef = ref<{ resetDraft: () => void } | null>(null);
const fissionTableRef = ref<{
  collect: (toolbarVerb: string) => Array<{ ItemId: string; ItemBizPK: string; Verb: string }>;
  currentCohortId: () => string;
} | null>(null);

function collectFissionDecisions(buttonId: string) {
  return fissionTableRef.value?.collect(buttonId) || [];
}

function fissionCohortId() {
  return fissionTableRef.value?.currentCohortId() || '';
}
const detailWriteLoading = ref(false);
const relationPanelRef = ref<InstanceType<typeof SailProcessRelationPanel> | null>(null);
const cancelLoading = ref(false);

function setFormRef(el: unknown) {
  slottedFormRef.value = (el as SailFormHost) || null;
}

const isOwner = computed(() => {
  const starter = String(field(processInstance.value, 'CreatedUserId', 'createdUserId') || '');
  return Boolean(userId.value) && starter === userId.value;
});

const bizFormComponent = ref<Component | null>(null);
const bizFormResolveError = ref('');

const effectiveFormBind = computed((): ResolvedFormBind | null => {
  const fromApi = resolvedFormBind.value;
  if (fromApi?.view && String(fromApi.viewType || '').toLowerCase() === 'component') {
    return fromApi;
  }
  const reg = lookupBizFormRegistry(bizChannel.value);
  if (reg) {
    return {
      viewType: reg.viewType,
      view: reg.view,
      params: fromApi?.params,
      source: fromApi?.source ? `${fromApi.source}+fe-registry` : 'fe-registry'
    };
  }
  return fromApi?.view ? fromApi : null;
});

const bizFormPanelProps = computed(() => {
  if (!effectiveFormBind.value) return {};
  return buildBizFormPanelProps({
    bizPk: bizPk.value,
    bizChannel: bizChannel.value,
    processInstance: processInstance.value,
    task: task.value,
    formBind: effectiveFormBind.value,
    nodePolicy: nodePolicy.value,
    fieldModes: fieldModes.value,
    fieldPermissions: fieldPermissions.value,
    buttonsSetting: buttonsSetting.value,
    opinionWall: opinionWall.value,
    opinionPolicy: opinionPolicy.value,
    currentAssignees: currentAssignees.value,
    removableAssignees: removableAssignees.value,
    nextNodes: nextNodes.value,
    previousNodes: previousNodes.value,
    activityInstances: activityInstances.value,
    canHandle: canHandle.value,
    isOwner: isOwner.value
  });
});

async function applyBizFormComponent(bind: ResolvedFormBind | null) {
  bizFormComponent.value = null;
  bizFormResolveError.value = '';
  if (!bind?.view) return;
  const vt = String(bind.viewType || 'component').toLowerCase();
  if (vt !== 'component') return;
  const comp = await resolveSailFormView(bind.view);
  if (!comp) {
    bizFormResolveError.value = `未找到业务表单组件：${bind.view}`;
    return;
  }
  bizFormComponent.value = comp;
}

watch(
  effectiveFormBind,
  b => {
    void applyBizFormComponent(b);
  },
  { immediate: true }
);

function resolveWriteActivityInstanceId(): string {
  const fromTask = String(pickField(task.value || {}, 'ActivityInstanceId', 'activityInstanceId') || '').trim();
  if (fromTask) return fromTask;
  const ready = activityInstances.value.find(a => {
    const st = Number(pickField(a, 'ActivityState', 'activityState') || 0);
    return st === 1 || st === 2;
  });
  if (ready) {
    return String(pickField(ready, 'ActivityInstanceId', 'activityInstanceId', 'Id', 'id') || '').trim();
  }
  const last = activityInstances.value[activityInstances.value.length - 1];
  return String(pickField(last || {}, 'ActivityInstanceId', 'activityInstanceId', 'Id', 'id') || '').trim();
}

async function ensureOpinionAuth(password?: string): Promise<boolean> {
  if (!opinionRequireAuth.value) return true;
  const pwd = String(password || '').trim();
  if (!pwd) {
    ElMessage.warning('请输入登录密码完成身份验证');
    return false;
  }
  try {
    const res = await verifyOpinionAuth({ Password: pwd });
    const packed = unpackSailResult(res);
    if (!packed.ok) {
      ElMessage.error(packed.message || '身份验证失败');
      return false;
    }
    return true;
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : '身份验证失败');
    return false;
  }
}

function currentTaskId() {
  return String(pickField(task.value || {}, 'TaskId', 'taskId', 'Id', 'id') || '').trim() || null;
}

function currentPiId() {
  return (
    String(
      pickField(processInstance.value || {}, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') ||
        pickField(task.value || {}, 'ProcessInstanceId', 'processInstanceId') ||
        ''
    ).trim() || null
  );
}

async function persistOpinion(payload: OpinionWallSubmitPayload, msg: string, activityInstanceId: string) {
  const res = await writeOpinion({
    TaskId: currentTaskId(),
    ActivityInstanceId: activityInstanceId,
    ProcessInstanceId: currentPiId(),
    Msg: msg,
    Attitude: payload.attitude || undefined,
    GroupKey: opinionWriteGroupKey.value || undefined,
    ReplyToTrackId: payload.replyToTrackId || undefined,
    AuthVerified: opinionRequireAuth.value ? true : undefined,
    Mentions: payload.mentions?.length ? payload.mentions : undefined,
    Attachments: opinionAllowAttachment.value ? payload.attachments : undefined
  });
  const packed = unpackSailResult(res);
  if (!packed.ok) throw new Error(packed.message || '写批示失败');
}

async function onOpinionWallSubmit(payload: OpinionWallSubmitPayload) {
  if (!canWriteOpinion.value) {
    ElMessage.warning('当前无权写批示');
    return;
  }
  const msg = String(payload.msg || '').trim();
  if (!msg) {
    ElMessage.warning('请输入批示意见');
    return;
  }
  const activityInstanceId = resolveWriteActivityInstanceId();
  if (!activityInstanceId) {
    ElMessage.warning('缺少活动实例，无法写批示');
    return;
  }
  detailWriteLoading.value = true;
  try {
    if (!(await ensureOpinionAuth(payload.authPassword))) return;
    await persistOpinion(payload, msg, activityInstanceId);
    ElMessage.success('批示已保存');
    opinionWallRef.value?.resetDraft();
    await load();
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    detailWriteLoading.value = false;
  }
}

function onOpinionNextNodes(nodes: Record<string, unknown>[]) {
  nextNodes.value = Array.isArray(nodes) ? nodes : [];
}

function onDebugFieldApply(payload: { fieldModes: Record<string, SailFieldMode>; fieldPermissions: any[] }) {
  fieldModes.value = { ...(payload.fieldModes || {}) };
  fieldPermissions.value = Array.isArray(payload.fieldPermissions) ? payload.fieldPermissions : [];
}

function onDebugFieldRestore() {
  debugDrawerVisible.value = false;
  load();
}

function onDone() {
  emit('done');
  if (isDebugMode.value) {
    const pi =
      pickField(processInstance.value || {}, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') ||
      pickField(task.value || {}, 'ProcessInstanceId', 'processInstanceId') ||
      props.processInstanceId ||
      '';
    const tid = pickField(task.value || {}, 'TaskId', 'taskId', 'Id', 'id') || props.taskId || '';
    if (pi) {
      router.push({
        path: '/sail/debug-hub',
        query: {
          processInstanceId: String(pi),
          ...(tid ? { anchorTaskId: String(tid) } : {})
        }
      });
      return;
    }
  }
  router.push({ path: '/sail/task-todo' });
}

function hasCustomBtn(id: string) {
  return buttonsSetting.value.some(b => isCustomButton(b) && b.enable !== false && String(b.id) === id);
}

function onCustomButton(b: SailButtonSetting) {
  emit('custom', b);
  const id = String(b?.id || '');
  switch (id) {
    case 'Print':
      onPrint();
      break;
    case 'Back':
      router.back();
      break;
    case 'Refresh':
      load();
      break;
    case 'RelateProcess':
      relationPanelRef.value?.openRelatePicker();
      break;
    case 'Save':
      ElMessage.info('保存：请由业务页接入草稿保存接口');
      break;
    case 'Download':
    case 'Export':
      ElMessage.info(`${b.displayName || id}：请由业务页接入导出/下载`);
      break;
    default:
      ElMessage.info(`未识别的自定义按钮：${id}`);
  }
}

function cancelContext() {
  const pi = processInstance.value || {};
  const t = task.value || {};
  return {
    UserId: userId.value,
    UserName: userName.value,
    ProcessId: String(pickField(pi, 'ProcessId', 'processId') || pickField(t, 'ProcessId', 'processId') || ''),
    Version: String(pickField(pi, 'Version', 'version') || pickField(t, 'Version', 'version') || '1'),
    ProcessInstanceId: String(
      pickField(pi, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') ||
        pickField(t, 'ProcessInstanceId', 'processInstanceId') ||
        ''
    ),
    TaskId: String(pickField(t, 'TaskId', 'taskId') || '') || null,
    BizPK: String(pickField(pi, 'BizPK', 'bizPK', 'AppInstanceId', 'appInstanceId') || ''),
    BizChannel: String(pickField(pi, 'BizChannel', 'bizChannel', 'AppName', 'appName') || '')
  };
}

function assertCancelOk(data: any) {
  const entity = unpackSailResult(data);
  const status = Number(pickField(entity as any, 'Status', 'status') ?? data?.Status ?? data?.status);
  if (status === -1 || (entity as any)?.Status === -1) {
    throw new Error(
      String(pickField(entity as any, 'Message', 'message') || data?.Message || data?.message || '撤销失败')
    );
  }
}

async function onCancel() {
  try {
    await ElMessageBox.confirm('确认撤销该审批中的申请？', '撤销', { type: 'warning' });
  } catch {
    return;
  }
  cancelLoading.value = true;
  try {
    const data = await buttonsOperation({
      ButtonId: 'Close',
      Context: cancelContext()
    });
    assertCancelOk(data);
    ElMessage.success('已撤销');
    router.push({ path: '/sail/process-my' });
  } catch (e: unknown) {
    ElMessage.error(e instanceof Error ? e.message : String(e));
  } finally {
    cancelLoading.value = false;
  }
}

function onPrint() {
  if (printTemplateEnable.value && printTemplate.value.trim()) {
    const bag: Record<string, string> = {
      Title: displayTitle.value,
      ProcessName: String(field(processInstance.value, 'ProcessName', 'processName') || ''),
      Starter: String(field(processInstance.value, 'CreatedUserName', 'createdUserName') || ''),
      ProcessInstanceId: String(
        field(processInstance.value, 'ProcessInstanceId', 'processInstanceId', 'Id', 'id') || ''
      ),
      ProcessId: String(field(processInstance.value, 'ProcessId', 'processId') || ''),
      BizCode: String(field(processInstance.value, 'BizCode', 'bizCode') || '')
    };
    Object.entries(formValues.value || {}).forEach(([k, v]) => {
      if (v === null || v === undefined) bag[k] = '';
      else if (typeof v === 'string') bag[k] = v;
      else bag[k] = JSON.stringify(v);
    });
    let html = printTemplate.value;
    html = html.replace(/\{([^{}]+)\}/g, (_, key: string) => {
      const k = String(key || '').trim();
      if (Object.hasOwn(bag, k)) return bag[k];
      const hit = Object.keys(bag).find(x => x.toLowerCase() === k.toLowerCase());
      return hit ? bag[hit] : '';
    });
    const win = window.open('', '_blank');
    if (!win) {
      ElMessage.warning('浏览器拦截了打印窗口');
      return;
    }
    win.document.open();
    win.document.write(html);
    win.document.close();
    win.focus();
    win.print();
    return;
  }
  window.print();
}

defineExpose({ load, formHost });
</script>

<template>
  <div v-loading="loading" class="sf-detail-page">
    <ElAlert
      v-if="err"
      :title="err"
      type="error"
      show-icon
      :closable="false"
      class="sf-detail-page__alert sf-no-print"
    />

    <div class="sf-detail-page__main">
      <ElCard shadow="never" class="sf-detail-page__card">
        <div class="sf-detail-page__head">
          <div class="sf-detail-page__head-top">
            <div class="sf-detail-page__title-row">
              <h1 class="sf-detail-page__title">
                {{ displayTitle }}
              </h1>
              <span class="sf-detail-page__sn">
                编号：{{ field(task || processInstance, 'AppInstanceId', 'appInstanceId') || '-' }}
              </span>
              <ElTag v-if="taskHurry > 0" type="danger" size="small" effect="plain">
                {{ hurryLabel(taskHurry) }}
              </ElTag>
              <ElTag :type="processStateTag.type" size="small" effect="light">
                {{ processStateTag.label }}
              </ElTag>
              <ElButton
                v-if="canCancel"
                type="danger"
                link
                class="sf-no-print"
                :loading="cancelLoading"
                @click="onCancel"
              >
                撤销
              </ElButton>
            </div>
            <div class="sf-detail-page__head-actions sf-no-print">
              <SailOperationBar
                v-if="task && (canHandle || canWithdraw || canResend || canClose || canJump)"
                layout="header"
                :task="task"
                :process-instance="processInstance"
                :next-nodes="nextNodes"
                :previous-nodes="previousNodes"
                :form-values="formValues"
                :field-modes="fieldModes"
                :form-ref="formHost"
                :can-handle="canHandle"
                :show-approve="showApproveByPolicy"
                :show-withdraw="canWithdraw"
                :show-resend="canResend"
                :show-close="canClose"
                :show-jump="canJump"
                :has-back-src="hasBackSrc"
                :is-last-task="isLastTask"
                :buttons-setting="buttonsSetting"
                :assignee-role="assigneeRole"
                :consult-pending="consultPending"
                :open-participant-count="openParticipantCount"
                :sign-enable="signEnable"
                :reason-require="reasonRequire"
                :opinion-policy="opinionPolicy"
                :removable-assignees="removableAssignees"
                :current-assignees="currentAssignees"
                :fission-cohort-id="fissionCohortId()"
                :collect-fission-decisions="collectFissionDecisions"
                @done="onDone"
                @custom="onCustomButton"
                @next-nodes="onOpinionNextNodes"
              />
              <ElButton v-if="isDebugMode" type="danger" link @click="debugDrawerVisible = true">调试面板</ElButton>
              <ElButton v-if="!hasCustomBtn('Refresh')" link :loading="loading" @click="load">刷新</ElButton>
              <ElButton v-if="!hasCustomBtn('Print')" link @click="onPrint">打印</ElButton>
              <ElButton v-if="!hasCustomBtn('Back')" link @click="router.back()">返回</ElButton>
            </div>
          </div>
          <ElDivider class="sf-detail-page__divider" />
          <ElAlert
            v-if="taskTips"
            class="sf-detail-page__tips sf-no-print"
            type="warning"
            show-icon
            :closable="false"
            :title="taskTips"
          />
          <div class="sf-detail-page__meta">
            <div class="sf-detail-page__starter">
              <ElAvatar :size="28" class="sf-detail-page__avatar">
                {{ starterInitial }}
              </ElAvatar>
              <span>{{ field(processInstance, 'CreatedUserName', 'createdUserName') || '-' }}</span>
            </div>
            <span class="sf-detail-page__meta-muted">
              {{ formatTime(field(processInstance, 'CreatedDateTime', 'createdDateTime')) }} 提交
            </span>
            <span
              v-if="field(task, 'ActivityName', 'activityName') || displaySummary"
              class="sf-detail-page__meta-muted sf-detail-page__node"
            >
              <template v-if="field(task, 'ActivityName', 'activityName')">
                当前节点 · {{ field(task, 'ActivityName', 'activityName') }}
              </template>
              <ElTooltip v-if="displaySummary" :content="displaySummary" placement="top" :show-after="200">
                <ElIcon class="sf-detail-page__summary-icon" tabindex="0" aria-label="查看摘要">
                  <InfoFilled />
                </ElIcon>
              </ElTooltip>
            </span>
          </div>
        </div>

        <ElTabs v-model="activeTab" class="sf-detail-page__tabs">
          <ElTabPane label="审批详情" name="form">
            <div class="sf-detail-page__pane">
              <slot
                v-if="hasFormSlot"
                name="form"
                :task="task"
                :process-instance="processInstance"
                :form-values="formValues"
                :field-modes="fieldModes"
                :field-permissions="fieldPermissions"
                :can-handle="canHandle"
                :biz-pk="bizPk"
                :reload="load"
                :set-form-ref="setFormRef"
              />
              <template v-else>
                <component
                  :is="bizFormComponent"
                  v-if="bizFormComponent"
                  class="sf-detail-page__leave"
                  v-bind="bizFormPanelProps"
                />
                <SailFormRender
                  v-else-if="formConf || formFieldsJson"
                  ref="defaultFormRef"
                  v-model="formValues"
                  :conf="formConf"
                  :fields-json="formFieldsJson"
                  :permissions="fieldPermissions"
                  :field-modes="fieldModes"
                  :title="formTitle || '业务表单'"
                  :disabled="!canHandle"
                />
                <ElEmpty
                  v-else
                  :description="bizFormResolveError || '未绑定业务表单或动态表单'"
                  :image-size="72"
                />
              </template>

              <SailFissionItemTable
                ref="fissionTableRef"
                :previous-nodes="previousNodes"
                :fission="fissionWorkbench"
                :can-handle="canHandle"
                :has-back-src="hasBackSrc"
              />

              <div v-if="attachBizId" class="sf-detail-page__attach sf-no-print">
                <HHAttachPanel
                  task="SailTask"
                  :business-oid="attachBizId"
                  :read-only="!canHandle"
                  title="办理附件"
                  upload-mode="button"
                />
              </div>

              <SailOpinionWall
                v-if="opinionWall?.enabled || opinionWall?.Enabled"
                ref="opinionWallRef"
                :wall="opinionWall"
                :sign-fields="opinionPolicySignFields"
                :can-write="canWriteOpinion"
                :write-group-key="opinionWriteGroupKey"
                :allow-reply="opinionAllowReply"
                :allow-attachment="opinionAllowAttachment"
                :require-auth="opinionRequireAuth"
                :show-attitude="opinionShowAttitude"
                :attitudes="opinionAttitudes"
                :submitting="detailWriteLoading"
                @submit="onOpinionWallSubmit"
              />

              <div v-if="ruleSetCodes.length || aiConfigUuids.length" class="sf-detail-page__refs sf-no-print">
                <span class="sf-detail-page__refs-label">引用</span>
                <ElTag
                  v-for="code in ruleSetCodes"
                  :key="`r-${code}`"
                  type="success"
                  effect="plain"
                  class="sf-detail-page__ref-tag"
                  @click="router.push({ path: '/sail/rulesets', query: { code } })"
                >
                  规则 {{ code }}
                </ElTag>
                <ElTag
                  v-for="uuid in aiConfigUuids"
                  :key="`a-${uuid}`"
                  type="warning"
                  effect="plain"
                  class="sf-detail-page__ref-tag"
                  @click="router.push({ path: '/sail/ai-models', query: { configUUID: uuid } })"
                >
                  AI {{ uuid }}
                </ElTag>
              </div>
            </div>
          </ElTabPane>

          <ElTabPane label="流程图" name="diagram" lazy>
            <div class="sf-detail-page__pane">
              <SailProcessDiagramViewer
                :xml="processXml"
                :activity-instances="activityInstances"
                :current-activity-id="currentDiagramActivityId"
                :activity-opinions="activityOpinions"
              />
            </div>
          </ElTabPane>

          <ElTabPane label="流程记录" name="record">
            <div class="sf-detail-page__pane">
              <SailFissionHistory :fission="fissionWorkbench" />
              <SailProcessRecordPanel
                :activity-instances="activityInstances"
                :activity-opinions="activityOpinions"
                :tracks="tracks"
                :opinion-wall="opinionWall"
                :next-node-hint="nextNodeHint"
                :sign-fields="opinionPolicySignFields"
              />
            </div>
          </ElTabPane>

          <ElTabPane label="关联流程" name="related">
            <div class="sf-detail-page__pane">
              <SailProcessRelationPanel ref="relationPanelRef" :process-instance-id="currentProcessInstanceId" />
            </div>
          </ElTabPane>

          <ElTabPane label="流程说明" name="instruction" lazy>
            <div class="sf-detail-page__pane">
              <div v-if="instructionHtml" class="sf-detail-page__instruction" v-html="instructionHtml" />
              <ElEmpty v-else description="暂无流程说明" :image-size="72" />
            </div>
          </ElTabPane>
        </ElTabs>
      </ElCard>

      <SailFlowDebugDrawer
        v-model="debugDrawerVisible"
        :field-permissions="fieldPermissions"
        :field-modes="fieldModes"
        :form-fields-json="formFieldsJson"
        :form-values="formValues"
        :process-xml="processXml"
        :activity-id="currentDiagramActivityId"
        :process-rule-set-codes="ruleSetCodes"
        @apply="onDebugFieldApply"
        @restore="onDebugFieldRestore"
      />
    </div>
  </div>
</template>

<style scoped>
.sf-detail-page {
  width: 100%;
  flex: 0 0 auto;
  min-width: 0;
  height: auto !important;
  min-height: 100%;
  display: flex;
  flex-direction: column;
  gap: 12px;
  padding: 12px;
  background: transparent;
  box-sizing: border-box;
}
.sf-detail-page__alert {
  flex-shrink: 0;
}
.sf-detail-page__main {
  flex: 0 0 auto;
  display: flex;
  flex-direction: column;
  gap: 0;
  position: relative;
}
.sf-detail-page__card {
  flex: 0 0 auto;
  display: flex;
  flex-direction: column;
  border-radius: 10px;
}
.sf-detail-page__card :deep(.el-card__body) {
  flex: 0 0 auto;
  display: flex;
  flex-direction: column;
  padding: 14px 20px 72px;
}
.sf-detail-page__head-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}
.sf-detail-page__sn {
  flex-shrink: 0;
  font-size: 13px;
  font-weight: 400;
  color: #878c93;
  line-height: 1.4;
  white-space: nowrap;
}
.sf-detail-page__head-actions {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
  justify-content: flex-end;
  flex-shrink: 0;
}
.sf-detail-page__divider {
  margin: 8px 0 12px;
}
.sf-detail-page__title-row {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
  min-width: 0;
  flex: 1 1 auto;
}
.sf-detail-page__title {
  margin: 0;
  font-size: 22px;
  font-weight: 700;
  line-height: 1.35;
  color: var(--el-text-color-primary);
}
.sf-detail-page__meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px 16px;
  margin-top: 10px;
  font-size: 13px;
  min-height: 35px;
}
.sf-detail-page__starter {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  padding: 4px 10px 4px 4px;
  border-radius: 999px;
  background: var(--el-fill-color-light);
}
.sf-detail-page__avatar {
  background: var(--el-color-primary);
  color: #fff;
  font-size: 13px;
}
.sf-detail-page__meta-muted {
  color: #878c93;
}
.sf-detail-page__node {
  display: inline-flex;
  align-items: center;
  gap: 4px;
}
.sf-detail-page__summary-icon {
  font-size: 15px;
  color: #878c93;
  cursor: help;
  outline: none;
}
.sf-detail-page__summary-icon:hover,
.sf-detail-page__summary-icon:focus-visible {
  color: var(--el-color-primary);
}
.sf-detail-page__tabs {
  flex: 0 0 auto;
  display: flex;
  flex-direction: column;
  margin-top: 8px;
}
.sf-detail-page__tabs :deep(.el-tabs__header) {
  margin-bottom: 8px;
}
.sf-detail-page__tabs :deep(.el-tabs__content) {
  flex: 0 0 auto;
  overflow: visible;
}
.sf-detail-page__pane {
  padding: 8px 0 16px;
}
.sf-detail-page__instruction {
  line-height: 1.7;
  word-break: break-word;
}
.sf-detail-page__instruction :deep(img) {
  max-width: 100%;
}
.sf-detail-page__refs {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  margin-top: 16px;
  padding-top: 12px;
  border-top: 1px dashed var(--el-border-color-lighter);
}
.sf-detail-page__refs-label {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-detail-page__ref-tag {
  cursor: pointer;
}
.sf-detail-page__attach {
  margin-top: 16px;
  padding-top: 12px;
  border-top: 1px dashed var(--el-border-color-lighter);
}
@media print {
  .sf-no-print {
    display: none !important;
  }
  .sf-detail-page {
    padding: 0;
    background: #fff;
  }
  .sf-detail-page__card {
    border: none;
    box-shadow: none;
  }
  .sf-detail-page__card :deep(.el-card__body) {
    padding-bottom: 16px;
  }
  .sf-detail-page :deep(.sf-opinion-wall) {
    page-break-inside: avoid;
  }
}
</style>

<style>
.mainpan-lv2:has(> .sf-detail-page),
.borderless-content .mainpan-lv2:has(> .sf-detail-page) {
  height: auto !important;
  min-height: 100%;
}
.mainpan-lv2:has(> .sf-detail-page) > .sf-detail-page {
  height: auto !important;
  min-height: 100%;
}
</style>
