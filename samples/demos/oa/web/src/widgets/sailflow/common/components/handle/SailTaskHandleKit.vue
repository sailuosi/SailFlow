<template>
  <div v-loading="loading" class="sf-handle-kit">
    <el-alert v-if="err" :title="err" type="error" show-icon :closable="false" class="sf-handle-kit__alert" />
    <template v-else-if="task">
      <div v-if="showToolbar" class="sf-handle-kit__bar sf-no-print">
        <SailOperationBar
          v-if="canHandle || showWithdraw || showResend"
          layout="header"
          :task="task"
          :process-instance="processInstance"
          :next-nodes="nextNodes"
          :previous-nodes="previousNodes"
          :form-values="{}"
          :can-handle="canHandle"
          :show-approve="canHandle && showApprove"
          :show-withdraw="showWithdraw"
          :show-resend="showResend"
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
          @done="onDone"
        />
      </div>
      <SailOpinionWall
        v-if="showOpinion && (opinionWall?.enabled || opinionWall?.Enabled)"
        class="sf-handle-kit__wall"
        :wall="opinionWall"
        :can-write="false"
      />
      <SailTaskTimeline
        v-if="showTimeline"
        class="sf-handle-kit__tl"
        :activity-instances="activityInstances"
        :activity-opinions="activityOpinions"
      />
    </template>
    <el-empty v-else-if="!loading" description="未加载到待办" :image-size="64" />
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { getApprovalWorkbench } from '@sail/api/runtime';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';
import { useSailCurrentUser } from '@sail-dialect/adapters/currentUser';
import {
  defaultButtonsSetting,
  mergeButtonsSetting,
  type SailButtonSetting
} from '@sail/bpmn/buttonsCatalog';
import SailOperationBar from './SailOperationBar.vue';
import SailOpinionWall from './SailOpinionWall.vue';
import SailTaskTimeline from './SailTaskTimeline.vue';

defineOptions({ name: 'SailTaskHandleKit' });

const props = withDefaults(
  defineProps<{
    taskId?: string | null;
    processInstanceId?: string | null;
    showToolbar?: boolean;
    showOpinion?: boolean;
    showTimeline?: boolean;
  }>(),
  {
    showToolbar: true,
    showOpinion: true,
    showTimeline: true
  }
);

const emit = defineEmits<{ done: [] }>();

const { userId } = useSailCurrentUser();
const loading = ref(false);
const err = ref('');
const task = ref<Record<string, unknown> | null>(null);
const processInstance = ref<Record<string, unknown> | null>(null);
const nextNodes = ref<Record<string, unknown>[]>([]);
const previousNodes = ref<Record<string, unknown>[]>([]);
const activityInstances = ref<Record<string, unknown>[]>([]);
const activityOpinions = ref<Record<string, { comment?: string; signPicUrl?: string }>>({});
const buttonsSetting = ref<SailButtonSetting[]>(defaultButtonsSetting());
const hasBackSrc = ref(false);
const isLastTask = ref(true);
const assigneeRole = ref<number | null>(null);
const consultPending = ref(false);
const openParticipantCount = ref(0);
const signEnable = ref(false);
const reasonRequire = ref(false);
const opinionPolicy = ref<Record<string, unknown> | null>(null);
const opinionWall = ref<Record<string, unknown> | null>(null);
const removableAssignees = ref<any[]>([]);
const currentAssignees = ref<any[]>([]);
const resubmitMode = ref('ReturnToSender');

const canHandle = computed(() => {
  if (!task.value) return false;
  const assigned = String(pickField(task.value, 'SignId', 'signId') || '');
  const state = Number(pickField(task.value, 'ActivityState', 'activityState') || 0);
  return assigned === userId.value && (state === 1 || state === 2);
});

const showWithdraw = computed(() => false);
const showResend = computed(() => {
  if (!hasBackSrc.value || !canHandle.value) return false;
  return resubmitMode.value === 'ReturnToSender' || resubmitMode.value === 'UserChoose';
});
const showApprove = computed(() => {
  if (!canHandle.value) return false;
  if (!hasBackSrc.value) return true;
  return resubmitMode.value === 'ForwardNormal' || resubmitMode.value === 'UserChoose';
});

async function load() {
  const tid = String(props.taskId || '').trim();
  const pi = String(props.processInstanceId || '').trim();
  task.value = null;
  err.value = '';
  if (!tid && !pi) return;
  loading.value = true;
  try {
    const data = await getApprovalWorkbench({
      TaskId: tid || undefined,
      ProcessInstanceId: pi || undefined
    });
    const r = unpackSailResult<Record<string, unknown>>(data);
    if ((data as any)?.Status === -1 || (data as any)?.status === -1) {
      err.value = r.message || '加载办理上下文失败';
      return;
    }
    const entity = r.entity || {};
    task.value = (pickField(entity, 'Task', 'task') as Record<string, unknown>) || null;
    processInstance.value =
      (pickField(entity, 'ProcessInstance', 'processInstance') as Record<string, unknown>) || null;
    nextNodes.value =
      (pickField(entity, 'NextNodes', 'nextNodes') as Record<string, unknown>[]) || [];
    previousNodes.value =
      (pickField(entity, 'PreviousNodes', 'previousNodes') as Record<string, unknown>[]) || [];
    activityInstances.value =
      (pickField(entity, 'ActivityInstances', 'activityInstances') as Record<string, unknown>[]) ||
      [];
    const rawButtons = pickField(entity, 'ButtonsSetting', 'buttonsSetting');
    buttonsSetting.value = mergeButtonsSetting(
      Array.isArray(rawButtons) ? (rawButtons as SailButtonSetting[]) : null
    );
    const backSrcId = String(
      pickField(entity, 'BackSrcActInstanceId', 'backSrcActInstanceId') || ''
    ).trim();
    hasBackSrc.value = !!(
      pickField(entity, 'HasBackSrc', 'hasBackSrc') === true ||
      pickField(entity, 'HasBackSrc', 'hasBackSrc') === 'true' ||
      backSrcId
    );
    const rawLast = pickField(entity, 'IsLastTask', 'isLastTask');
    isLastTask.value = rawLast === false || rawLast === 'false' ? false : true;
    const roleRaw = pickField(entity, 'AssigneeRole', 'assigneeRole');
    assigneeRole.value =
      roleRaw === null || roleRaw === undefined || roleRaw === '' ? null : Number(roleRaw);
    consultPending.value = !!(
      pickField(entity, 'ConsultPending', 'consultPending') === true ||
      pickField(entity, 'ConsultPending', 'consultPending') === 'true'
    );
    openParticipantCount.value = Number(
      pickField(entity, 'OpenParticipantCount', 'openParticipantCount') || 0
    );
    const policy = pickField(entity, 'NodePolicy', 'nodePolicy') as Record<string, unknown> | null;
    signEnable.value = !!(pickField(policy || {}, 'SignEnable', 'signEnable') === true);
    reasonRequire.value = !!(pickField(policy || {}, 'ReasonRequire', 'reasonRequire') === true);
    opinionPolicy.value =
      (pickField(entity, 'OpinionPolicy', 'opinionPolicy') as Record<string, unknown>) || null;
    opinionWall.value =
      (pickField(entity, 'OpinionWall', 'opinionWall') as Record<string, unknown>) || null;
    removableAssignees.value =
      (pickField(entity, 'RemovableAssignees', 'removableAssignees') as any[]) || [];
    currentAssignees.value =
      (pickField(entity, 'CurrentAssignees', 'currentAssignees') as any[]) || [];
    const mode = String(pickField(entity, 'ResubmitMode', 'resubmitMode') || 'ReturnToSender');
    resubmitMode.value =
      mode === 'ForwardNormal' || mode === 'UserChoose' ? mode : 'ReturnToSender';

    const opinionsRaw = pickField(entity, 'ActivityOpinions', 'activityOpinions');
    const nextOpinions: Record<string, { comment?: string; signPicUrl?: string }> = {};
    if (opinionsRaw && typeof opinionsRaw === 'object' && !Array.isArray(opinionsRaw)) {
      Object.entries(opinionsRaw as Record<string, Record<string, unknown>>).forEach(([k, v]) => {
        if (!k || !v || typeof v !== 'object') return;
        nextOpinions[k] = {
          comment: String(pickField(v, 'Comment', 'comment') || '') || undefined,
          signPicUrl: String(pickField(v, 'SignPicUrl', 'signPicUrl') || '') || undefined
        };
      });
    }
    activityOpinions.value = nextOpinions;
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

function onDone() {
  emit('done');
  void load();
}

watch(
  () => [props.taskId, props.processInstanceId] as const,
  () => {
    void load();
  },
  { immediate: true }
);

defineExpose({ reload: load });
</script>

<style scoped>
.sf-handle-kit__alert {
  margin-bottom: 12px;
}
.sf-handle-kit__bar {
  margin-bottom: 12px;
}
.sf-handle-kit__wall,
.sf-handle-kit__tl {
  margin-top: 12px;
}
</style>
