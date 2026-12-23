<script setup lang="ts">
import { computed } from 'vue';
import { formatTime } from '@sail/utils/formatTime';
import { resolvePublicFileUrl } from '@sail/utils/publicFileUrl';
import SailOpinionWall from '@sail/components/handle/SailOpinionWall.vue';
import {
  ACTIVITY_STATE,
  type SailActivityOpinion,
  field,
  useSailHandleWorkbench
} from '@sail/components/handle/useSailHandleWorkbench';

defineOptions({ name: 'SailProcessRecordPanel' });

const props = withDefaults(
  defineProps<{
    /** 传入则不自拉；未传且有 processInstanceId / taskId 时内部拉工作台 */
    activityInstances?: Record<string, unknown>[] | null;
    activityOpinions?: Record<string, SailActivityOpinion> | null;
    opinionWall?: Record<string, unknown> | null;
    nextNodeHint?: string | null;
    signFields?: string | null;
    processInstanceId?: string | null;
    taskId?: string | null;
  }>(),
  {
    activityInstances: undefined,
    activityOpinions: undefined,
    opinionWall: undefined,
    nextNodeHint: undefined,
    signFields: undefined,
    processInstanceId: undefined,
    taskId: undefined
  }
);

const selfLoad = computed(
  () =>
    (props.activityInstances === null || props.activityInstances === undefined) &&
    Boolean(String(props.processInstanceId || '').trim() || String(props.taskId || '').trim())
);

const wb = useSailHandleWorkbench(() =>
  selfLoad.value
    ? {
        taskId: props.taskId,
        processInstanceId: props.processInstanceId
      }
    : { idle: true }
);

const selfLoading = computed(() => selfLoad.value && wb.loading.value);
const selfErr = computed(() => (selfLoad.value ? wb.err.value : ''));

const resolvedInstances = computed(() => (selfLoad.value ? wb.activityInstances.value : props.activityInstances || []));
const resolvedOpinions = computed(() => (selfLoad.value ? wb.activityOpinions.value : props.activityOpinions || {}));
const resolvedWall = computed(() => (selfLoad.value ? wb.opinionWall.value : props.opinionWall || null));
const resolvedHint = computed(() => (selfLoad.value ? wb.nextNodeHint.value : String(props.nextNodeHint || '')));
const resolvedSignFields = computed(() =>
  selfLoad.value ? wb.opinionPolicySignFields.value : String(props.signFields || 'name,date,time')
);
const wallEnabled = computed(() => Boolean(resolvedWall.value?.enabled || resolvedWall.value?.Enabled));

function opinionOf(a: Record<string, unknown>) {
  const id = String(field(a, 'ActivityInstanceId', 'activityInstanceId', 'Id', 'id') || '').trim();
  if (!id) return undefined;
  return resolvedOpinions.value[id];
}

function signDisplayUrl(raw?: string | null) {
  return resolvePublicFileUrl(raw);
}

function activityStateLabel(a: Record<string, unknown>) {
  const st = Number(field(a, 'ActivityState', 'activityState') || 0);
  return ACTIVITY_STATE[st] || `状态 ${st}`;
}

function activityTimelineType(a: Record<string, unknown>) {
  const st = Number(field(a, 'ActivityState', 'activityState') || 0);
  if (st === 4) return 'success';
  if (st === 1 || st === 2) return 'primary';
  if (st === 6 || st === 7) return 'warning';
  return 'info';
}
</script>

<template>
  <div v-loading="selfLoading" class="sf-record-panel">
    <ElAlert v-if="selfErr" :title="selfErr" type="error" show-icon :closable="false" class="sf-record-panel__alert" />
    <SailOpinionWall v-if="wallEnabled" :wall="resolvedWall" :sign-fields="resolvedSignFields" :can-write="false" />
    <ElAlert
      v-if="resolvedHint"
      type="info"
      :closable="false"
      show-icon
      class="sf-record-panel__next-hint"
      :title="resolvedHint"
    />
    <ElTimeline v-if="resolvedInstances.length">
      <ElTimelineItem
        v-for="a in resolvedInstances"
        :key="String(field(a, 'ActivityInstanceId', 'activityInstanceId', 'Id', 'id'))"
        :timestamp="formatTime(field(a, 'CreatedDateTime', 'createdDateTime'))"
        placement="top"
        :type="activityTimelineType(a)"
      >
        <div class="sf-record-panel__tl-title">
          {{ field(a, 'ActivityName', 'activityName') || field(a, 'ActivityId', 'activityId') }}
          <ElTag size="small" effect="plain">{{ activityStateLabel(a) }}</ElTag>
        </div>
        <div class="sf-record-panel__tl-sub">
          <span v-if="field(a, 'SignNames', 'signNames')">办理人 {{ field(a, 'SignNames', 'signNames') }}</span>
          <span v-if="field(a, 'EndedUserName', 'endedUserName')">
            · 完成人 {{ field(a, 'EndedUserName', 'endedUserName') }}
          </span>
          <span v-if="field(a, 'EndedDateTime', 'endedDateTime')">
            · {{ formatTime(field(a, 'EndedDateTime', 'endedDateTime')) }}
          </span>
        </div>
        <div v-if="opinionOf(a)?.comment" class="sf-record-panel__tl-opinion">
          审批意见：{{ opinionOf(a)?.comment }}
        </div>
        <div v-if="opinionOf(a)?.signPicUrl" class="sf-record-panel__tl-sign">
          签名：
          <ElImage
            class="sf-record-panel__tl-sign-img"
            :src="signDisplayUrl(opinionOf(a)?.signPicUrl)"
            :preview-src-list="[signDisplayUrl(opinionOf(a)?.signPicUrl)]"
            fit="contain"
          />
        </div>
      </ElTimelineItem>
    </ElTimeline>
    <ElEmpty v-else-if="!selfLoading" description="暂无活动记录" :image-size="72" />
  </div>
</template>

<style scoped>
.sf-record-panel__alert {
  margin-bottom: 12px;
}
.sf-record-panel__next-hint {
  margin-bottom: 12px;
}
.sf-record-panel__tl-title {
  display: flex;
  align-items: center;
  gap: 8px;
  font-weight: 600;
}
.sf-record-panel__tl-sub {
  margin-top: 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-record-panel__tl-opinion,
.sf-record-panel__tl-sign {
  margin-top: 8px;
  padding: 8px 10px;
  font-size: 13px;
  color: #a5a5a5;
  background: #f8f8fa;
  border-radius: 6px;
}
.sf-record-panel__tl-sign-img {
  width: 90px;
  height: 40px;
  margin-left: 6px;
  vertical-align: middle;
}
</style>
