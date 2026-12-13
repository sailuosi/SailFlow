<template>
  <div class="sf-task-timeline">
    <el-timeline v-if="activityInstances.length">
      <el-timeline-item
        v-for="a in activityInstances"
        :key="String(field(a, 'ActivityInstanceId', 'activityInstanceId', 'Id', 'id'))"
        :timestamp="formatTime(field(a, 'CreatedDateTime', 'createdDateTime'))"
        placement="top"
        :type="activityTimelineType(a)"
      >
        <div class="sf-task-timeline__title">
          {{ field(a, 'ActivityName', 'activityName') || field(a, 'ActivityId', 'activityId') }}
          <el-tag size="small" effect="plain">{{ activityStateLabel(a) }}</el-tag>
        </div>
        <div class="sf-task-timeline__sub">
          <span v-if="field(a, 'SignNames', 'signNames')">
            办理人 {{ field(a, 'SignNames', 'signNames') }}
          </span>
          <span v-if="field(a, 'EndedUserName', 'endedUserName')">
            · 完成人 {{ field(a, 'EndedUserName', 'endedUserName') }}
          </span>
          <span v-if="field(a, 'EndedDateTime', 'endedDateTime')">
            · {{ formatTime(field(a, 'EndedDateTime', 'endedDateTime')) }}
          </span>
        </div>
        <div v-if="opinionOf(a)?.comment" class="sf-task-timeline__opinion">
          审批意见：{{ opinionOf(a)?.comment }}
        </div>
        <div v-if="opinionOf(a)?.signPicUrl" class="sf-task-timeline__sign">
          签名：
          <el-image
            class="sf-task-timeline__sign-img"
            :src="signDisplayUrl(opinionOf(a)?.signPicUrl)"
            :preview-src-list="[signDisplayUrl(opinionOf(a)?.signPicUrl)]"
            fit="contain"
          />
        </div>
      </el-timeline-item>
    </el-timeline>
    <el-empty v-else description="暂无活动记录" :image-size="72" />
  </div>
</template>

<script setup lang="ts">
import { formatTime } from '@sail/utils/formatTime';
import { resolvePublicFileUrl } from '@sail/utils/publicFileUrl';

defineOptions({ name: 'SailTaskTimeline' });

const props = defineProps<{
  activityInstances: Record<string, unknown>[];
  activityOpinions?: Record<string, { comment?: string; signPicUrl?: string }>;
}>();

const ACTIVITY_STATE: Record<number, string> = {
  1: '待办',
  2: '办理中',
  4: '已完成',
  5: '已挂起',
  6: '已撤销',
  7: '已退回'
};

function field(row: Record<string, unknown> | null | undefined, ...keys: string[]) {
  if (!row) return '';
  for (const k of keys) {
    const v = row[k];
    if (v != null && String(v) !== '') return v;
  }
  return '';
}

function activityStateLabel(a: Record<string, unknown>) {
  const st = Number(field(a, 'ActivityState', 'activityState') || 0);
  return ACTIVITY_STATE[st] || `状态 ${st}`;
}

function activityTimelineType(a: Record<string, unknown>) {
  const st = Number(field(a, 'ActivityState', 'activityState') || 0);
  if (st === 4) return 'success';
  if (st === 1 || st === 2) return 'primary';
  if (st === 7) return 'warning';
  if (st === 6) return 'info';
  return 'info';
}

function opinionOf(a: Record<string, unknown>) {
  const id = String(field(a, 'ActivityInstanceId', 'activityInstanceId', 'Id', 'id') || '');
  return props.activityOpinions?.[id];
}

function signDisplayUrl(raw?: string) {
  return resolvePublicFileUrl(raw || '') || '';
}
</script>

<style scoped>
.sf-task-timeline__title {
  display: flex;
  align-items: center;
  gap: 8px;
  font-weight: 500;
}
.sf-task-timeline__sub {
  margin-top: 4px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-task-timeline__opinion {
  margin-top: 6px;
  font-size: 13px;
}
.sf-task-timeline__sign {
  margin-top: 6px;
  font-size: 13px;
}
.sf-task-timeline__sign-img {
  height: 48px;
  max-width: 160px;
  vertical-align: middle;
}
</style>
