<template>
  <div v-loading="loading" class="sf-process-progress">
    <el-alert
      v-if="err"
      :title="err"
      type="error"
      show-icon
      :closable="false"
      class="sf-process-progress__alert"
    />
    <el-empty
      v-else-if="!loading && !resolvedId"
      description="尚未关联到流程实例"
      :image-size="64"
    />
    <template v-else-if="resolvedId">
      <div class="sf-process-progress__head">
        <div class="sf-process-progress__summary">
          <el-tag v-if="stateMeta" size="small" :type="stateMeta.type" effect="plain">
            {{ stateMeta.label }}
          </el-tag>
          <strong class="sf-process-progress__title">{{ displayTitle }}</strong>
          <span v-if="progressText" class="sf-process-progress__text">{{ progressText }}</span>
        </div>
        <div class="sf-process-progress__actions sf-no-print">
          <el-button size="small" :loading="loading" @click="load">刷新</el-button>
          <el-button size="small" type="primary" plain @click="openDetail">流程详情</el-button>
        </div>
      </div>
      <el-descriptions :column="2" size="small" border class="sf-process-progress__meta">
        <el-descriptions-item label="当前节点">{{ currentNode || '-' }}</el-descriptions-item>
        <el-descriptions-item label="流程编号">{{ flowNoText || '-' }}</el-descriptions-item>
        <el-descriptions-item label="发起人">{{ starterName || '-' }}</el-descriptions-item>
        <el-descriptions-item label="发起时间">{{ startedAt || '-' }}</el-descriptions-item>
      </el-descriptions>
      <div class="sf-process-progress__tl-title">办理轨迹</div>
      <SailTaskTimeline
        :activity-instances="activityInstances"
        :activity-opinions="activityOpinions"
      />
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import { getApprovalWorkbench, queryProcessInstances } from '@sail/api/runtime';
import { pickField, unpackSailResult } from '@sail/utils/sailResult';
import { processStateMeta } from '@sail/utils/processState';
import { formatTime } from '@sail/utils/formatTime';
import { bizPkQueryKeys } from '@sail/utils/billFlow';
import SailTaskTimeline from './SailTaskTimeline.vue';

defineOptions({ name: 'SailProcessProgress' });

const props = withDefaults(
  defineProps<{
    processInstanceId?: string | null;
    bizPk?: string | null;
    bizChannel?: string | null;
    progressText?: string | null;
    flowNo?: string | null;
  }>(),
  {
    processInstanceId: '',
    bizPk: '',
    bizChannel: '',
    progressText: '',
    flowNo: ''
  }
);

const router = useRouter();
const loading = ref(false);
const err = ref('');
const resolvedId = ref('');
const processInstance = ref<Record<string, unknown> | null>(null);
const activityInstances = ref<Record<string, unknown>[]>([]);
const activityOpinions = ref<Record<string, { comment?: string; signPicUrl?: string }>>({});

const stateMeta = computed(() =>
  processInstance.value ? processStateMeta(processInstance.value) : null
);
const displayTitle = computed(() => {
  const pi = processInstance.value || {};
  return (
    String(pickField(pi, 'Title', 'title') || pickField(pi, 'ProcessName', 'processName') || '') ||
    '流程进度'
  );
});
const progressText = computed(() => String(props.progressText || '').trim());
const flowNoText = computed(
  () =>
    String(props.flowNo || '').trim() ||
    String(pickField(processInstance.value || {}, 'ProcessCode', 'processCode') || '')
);
const starterName = computed(() =>
  String(
    pickField(processInstance.value || {}, 'CreatedUserName', 'createdUserName') ||
      pickField(processInstance.value || {}, 'CreatedUserId', 'createdUserId') ||
      ''
  )
);
const startedAt = computed(() => {
  const raw = pickField(processInstance.value || {}, 'CreatedDateTime', 'createdDateTime');
  return raw ? formatTime(raw) : '';
});
const currentNode = computed(() => {
  const running = activityInstances.value.find(a => {
    const st = Number(pickField(a, 'ActivityState', 'activityState') || 0);
    return st === 1 || st === 2;
  });
  if (running) {
    return String(
      pickField(running, 'ActivityName', 'activityName') ||
        pickField(running, 'ActivityId', 'activityId') ||
        ''
    );
  }
  const last = activityInstances.value[activityInstances.value.length - 1];
  return last
    ? String(pickField(last, 'ActivityName', 'activityName') || pickField(last, 'ActivityId', 'activityId') || '')
    : '';
});

function asList(data: unknown): Record<string, unknown>[] {
  const packed = unpackSailResult<unknown>(data);
  if (Array.isArray(packed.entity)) return packed.entity as Record<string, unknown>[];
  if (!data || typeof data !== 'object') return [];
  const o = data as Record<string, unknown>;
  const e = o.Entity ?? o.entity ?? o.Records ?? o.records ?? o.Items ?? o.items;
  return Array.isArray(e) ? (e as Record<string, unknown>[]) : [];
}

async function resolveInstanceId(): Promise<string> {
  const given = String(props.processInstanceId || '').trim();
  if (given && given !== '00000000-0000-0000-0000-000000000000') return given;
  const channel = String(props.bizChannel || '').trim();
  const keys = bizPkQueryKeys(props.bizPk);
  if (!keys.length) return '';
  for (const key of keys) {
    const data = await queryProcessInstances({
      BizPK: key,
      BizChannel: channel || undefined,
      PageIndex: 1,
      PageSize: 5
    });
    const rows = asList(data);
    const hit = rows.find(r => {
      const pk = String(pickField(r, 'BizPK', 'bizPK', 'bizPk') || '');
      return !pk || pk.toLowerCase() === key.toLowerCase();
    }) || rows[0];
    const id = String(pickField(hit || {}, 'ProcessInstanceId', 'processInstanceId') || '').trim();
    if (id) return id;
  }
  return '';
}

function unpackOpinions(entity: Record<string, unknown>) {
  const opinionsRaw = pickField(entity, 'ActivityOpinions', 'activityOpinions');
  const next: Record<string, { comment?: string; signPicUrl?: string }> = {};
  if (opinionsRaw && typeof opinionsRaw === 'object' && !Array.isArray(opinionsRaw)) {
    Object.entries(opinionsRaw as Record<string, Record<string, unknown>>).forEach(([k, v]) => {
      if (!k || !v || typeof v !== 'object') return;
      next[k] = {
        comment: String(pickField(v, 'Comment', 'comment') || '') || undefined,
        signPicUrl: String(pickField(v, 'SignPicUrl', 'signPicUrl') || '') || undefined
      };
    });
  }
  activityOpinions.value = next;
}

async function load() {
  loading.value = true;
  err.value = '';
  processInstance.value = null;
  activityInstances.value = [];
  activityOpinions.value = {};
  resolvedId.value = '';
  try {
    const id = await resolveInstanceId();
    resolvedId.value = id;
    if (!id) return;
    const data = await getApprovalWorkbench({ ProcessInstanceId: id });
    const packed = unpackSailResult<Record<string, unknown>>(data);
    if ((data as { Status?: number; status?: number })?.Status === -1 ||
        (data as { Status?: number; status?: number })?.status === -1) {
      err.value = packed.message || '加载流程进度失败';
      return;
    }
    const entity = packed.entity || {};
    processInstance.value =
      (pickField(entity, 'ProcessInstance', 'processInstance') as Record<string, unknown>) || null;
    activityInstances.value =
      (pickField(entity, 'ActivityInstances', 'activityInstances') as Record<string, unknown>[]) ||
      [];
    unpackOpinions(entity);
    if (!processInstance.value) {
      err.value = '未找到流程实例';
    }
  } catch (e: unknown) {
    err.value = e instanceof Error ? e.message : String(e);
  } finally {
    loading.value = false;
  }
}

function openDetail() {
  if (!resolvedId.value) return;
  router.push({ path: '/sail/process-detail', query: { processInstanceId: resolvedId.value } });
}

watch(
  () => [props.processInstanceId, props.bizPk, props.bizChannel],
  () => {
    void load();
  },
  { immediate: true }
);

defineExpose({ reload: load, processInstanceId: resolvedId });
</script>

<style scoped>
.sf-process-progress {
  min-height: 180px;
}
.sf-process-progress__alert {
  margin-bottom: 8px;
}
.sf-process-progress__head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 12px;
}
.sf-process-progress__summary {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}
.sf-process-progress__title {
  font-size: 15px;
}
.sf-process-progress__text {
  color: var(--el-text-color-secondary);
  font-size: 13px;
}
.sf-process-progress__actions {
  display: flex;
  gap: 8px;
  flex-shrink: 0;
}
.sf-process-progress__meta {
  margin-bottom: 16px;
}
.sf-process-progress__tl-title {
  margin: 0 0 8px;
  font-weight: 600;
}
</style>
