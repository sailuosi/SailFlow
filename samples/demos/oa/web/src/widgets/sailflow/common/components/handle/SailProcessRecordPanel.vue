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

const KIND_LABEL: Record<string, string> = {
  transition: '流转',
  assignee: '改人',
  lifecycle: '状态',
  copyto: '抄送',
  opinion: '批示'
};

const VERB_LABEL: Record<string, string> = {
  run: '通过',
  approve: '通过',
  start: '发起',
  withdraw: '撤回',
  sendback: '退回',
  reject: '驳回',
  reverse: '返签',
  jump: '跳转',
  close: '关闭',
  signforward: '加签',
  transfer: '转办',
  delegate: '委派',
  consult: '沟通',
  acknowledge: '阅办',
  recallconsult: '收回沟通',
  takeon: '认领',
  changeassignee: '改派',
  addassignee: '加人',
  removeassignee: '减签',
  addassist: '协办',
  addinform: '知会',
  urge: '催办',
  suspend: '挂起',
  resume: '恢复',
  cancel: '取消',
  discard: '作废',
  terminate: '终止',
  copyto: '抄送',
  resend: '返送',
  revise: '修订'
};

const HOP_LABEL: Record<string, string> = {
  '1': '前行',
  '2': '撤回',
  '4': '退回',
  '8': '返签',
  '14': '后退',
  '16': '循环',
  forward: '前行',
  withdrawed: '撤回',
  sendback: '退回',
  reversed: '返签',
  backward: '后退',
  loop: '循环'
};

const props = withDefaults(
  defineProps<{
    activityInstances?: Record<string, unknown>[] | null;
    activityOpinions?: Record<string, SailActivityOpinion> | null;
    tracks?: Record<string, unknown>[] | null;
    opinionWall?: Record<string, unknown> | null;
    nextNodeHint?: string | null;
    signFields?: string | null;
    processInstanceId?: string | null;
    taskId?: string | null;
  }>(),
  {
    activityInstances: undefined,
    activityOpinions: undefined,
    tracks: undefined,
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
const resolvedTracks = computed(() => {
  const raw = selfLoad.value ? wb.tracks.value : props.tracks;
  return Array.isArray(raw) ? raw : [];
});
const resolvedWall = computed(() => (selfLoad.value ? wb.opinionWall.value : props.opinionWall || null));
const resolvedHint = computed(() => (selfLoad.value ? wb.nextNodeHint.value : String(props.nextNodeHint || '')));
const resolvedSignFields = computed(() =>
  selfLoad.value ? wb.opinionPolicySignFields.value : String(props.signFields || 'name,date,time')
);
const wallEnabled = computed(() => Boolean(resolvedWall.value?.enabled || resolvedWall.value?.Enabled));
const replayTracks = computed(() => resolvedTracks.value.length > 0);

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

function kindOf(t: Record<string, unknown>) {
  return String(field(t, 'TrackKind', 'trackKind') || 'Transition').trim() || 'Transition';
}

function verbOf(t: Record<string, unknown>) {
  return String(field(t, 'VerbId', 'verbId') || '').trim();
}

function hopOf(t: Record<string, unknown>) {
  const raw = field(t, 'TransitionType', 'transitionType');
  if (raw === null || raw === undefined || raw === '') return '';
  return String(raw);
}

function trackTitle(t: Record<string, unknown>) {
  const kind = kindOf(t);
  const verb = verbOf(t);
  const hop = hopOf(t);
  const kindLabel = KIND_LABEL[kind.toLowerCase()] || kind;
  const verbLabel = verb ? VERB_LABEL[verb.toLowerCase()] || verb : '';
  const hopLabel = hop ? HOP_LABEL[hop.toLowerCase()] || HOP_LABEL[hop] || hop : '';
  const fromName = String(field(t, 'FromActName', 'fromActName') || field(t, 'FromActId', 'fromActId') || '');
  const toName = String(field(t, 'ToActName', 'toActName') || field(t, 'ToActId', 'toActId') || '');
  const route = hop && fromName && toName && fromName !== toName ? `${fromName} → ${toName}` : fromName || toName;
  return [kindLabel, verbLabel || hopLabel, route].filter(Boolean).join(' · ');
}

function isWithdrawnTrack(t: Record<string, unknown>) {
  return Number(field(t, 'RecordStatusInvalid', 'recordStatusInvalid') || 0) === 1;
}

function trackTimelineType(t: Record<string, unknown>) {
  if (isWithdrawnTrack(t)) return 'warning';
  const hop = hopOf(t).toLowerCase();
  if (hop === '2' || hop === '4' || hop === '8' || hop === '14' || hop === 'withdrawed' || hop === 'sendback' || hop === 'reversed' || hop === 'backward')
    return 'warning';
  if (kindOf(t).toLowerCase() === 'lifecycle') return 'danger';
  if (kindOf(t).toLowerCase() === 'assignee' || kindOf(t).toLowerCase() === 'copyto') return 'primary';
  return 'success';
}

function targetsOf(t: Record<string, unknown>) {
  const raw = String(field(t, 'TargetsJson', 'targetsJson') || '').trim();
  if (!raw) return '';
  try {
    const arr = JSON.parse(raw);
    if (!Array.isArray(arr)) return '';
    return arr
      .map((x) => String(x?.userName || x?.UserName || x?.userId || x?.UserId || '').trim())
      .filter(Boolean)
      .join('、');
  } catch {
    return '';
  }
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
    <ElTimeline v-if="replayTracks">
      <ElTimelineItem
        v-for="t in resolvedTracks"
        :key="String(field(t, 'TrackId', 'trackId', 'Id', 'id'))"
        :timestamp="formatTime(field(t, 'CreatedDateTime', 'createdDateTime'))"
        placement="top"
        :type="trackTimelineType(t)"
      >
        <div class="sf-record-panel__tl-title" :class="{ 'is-withdrawn': isWithdrawnTrack(t) }">
          {{ trackTitle(t) }}
          <ElTag size="small" effect="plain">{{ KIND_LABEL[kindOf(t).toLowerCase()] || kindOf(t) }}</ElTag>
          <ElTag v-if="isWithdrawnTrack(t)" size="small" type="warning" effect="plain">已撤回</ElTag>
        </div>
        <div class="sf-record-panel__tl-sub">
          <span v-if="field(t, 'CreatedUserName', 'createdUserName')">
            {{ field(t, 'CreatedUserName', 'createdUserName') }}
          </span>
          <span v-if="targetsOf(t)"> · 接收 {{ targetsOf(t) }}</span>
          <span v-if="field(t, 'Source', 'source')"> · {{ field(t, 'Source', 'source') }}</span>
        </div>
        <div v-if="field(t, 'Msg', 'msg')" class="sf-record-panel__tl-opinion">
          {{ field(t, 'Msg', 'msg') }}
        </div>
        <div v-if="field(t, 'SignPicUrl', 'signPicUrl')" class="sf-record-panel__tl-sign">
          签名：
          <ElImage
            class="sf-record-panel__tl-sign-img"
            :src="signDisplayUrl(String(field(t, 'SignPicUrl', 'signPicUrl') || ''))"
            :preview-src-list="[signDisplayUrl(String(field(t, 'SignPicUrl', 'signPicUrl') || ''))]"
            fit="contain"
          />
        </div>
      </ElTimelineItem>
    </ElTimeline>
    <ElTimeline v-else-if="resolvedInstances.length">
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
    <ElEmpty v-else-if="!selfLoading" description="暂无办理痕迹" :image-size="72" />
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
.sf-record-panel__tl-title.is-withdrawn {
  color: var(--el-text-color-secondary);
  text-decoration: line-through;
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
