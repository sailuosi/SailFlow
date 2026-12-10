<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import {
  getTaskDetail,
  rejectTask,
  runTask,
  type DemoTaskRow,
} from '../api/demo';
import { useDemoSession } from '../composables/useDemoSession';
import { formatTime } from '@sail/utils/formatTime';
import { processStateMeta } from '@sail/utils/processState';

const route = useRoute();
const router = useRouter();
const { ensureUsers, currentUser, userId } = useDemoSession();

const loading = ref(false);
const submitting = ref(false);
const error = ref('');
const activeTab = ref('form');
const comment = ref('');

const canHandle = ref(false);
const task = ref<DemoTaskRow | null>(null);
const processInstance = ref<Record<string, any> | null>(null);
const activityInstances = ref<Array<Record<string, any>>>([]);
const formHint = ref('');

const mode = computed(() => String(route.query.mode || 'todo'));
const taskId = computed(() => String(route.query.taskId || ''));

const displayTitle = computed(() => {
  const pi = processInstance.value;
  const t = task.value;
  return (
    pi?.title ||
    pi?.Title ||
    t?.title ||
    t?.processName ||
    t?.activityName ||
    '流程办理'
  );
});

const processStateTag = computed(() =>
  processStateMeta(processInstance.value || task.value || undefined),
);

const showToolbar = computed(() => canHandle.value && mode.value !== 'done');

const ACTIVITY_STATE: Record<number, { label: string; type: 'primary' | 'success' | 'warning' | 'info' | 'danger' }> = {
  1: { label: '就绪', type: 'info' },
  2: { label: '运行中', type: 'warning' },
  4: { label: '已完成', type: 'success' },
  5: { label: '挂起', type: 'info' },
  6: { label: '取消', type: 'danger' },
  7: { label: '撤回', type: 'danger' },
};

function field(row: any, ...keys: string[]) {
  if (!row) return undefined;
  for (const k of keys) {
    if (row[k] != null && row[k] !== '') return row[k];
  }
  return undefined;
}

function activityStateMeta(a: Record<string, any>) {
  const st = Number(field(a, 'activityState', 'ActivityState') ?? 0);
  return ACTIVITY_STATE[st] || { label: `状态 ${st}`, type: 'info' as const };
}

function timelineType(a: Record<string, any>) {
  return activityStateMeta(a).type === 'success'
    ? 'success'
    : activityStateMeta(a).type === 'warning'
      ? 'warning'
      : activityStateMeta(a).type === 'danger'
        ? 'danger'
        : 'primary';
}

async function load() {
  if (!taskId.value) {
    error.value = '缺少 taskId';
    return;
  }
  loading.value = true;
  error.value = '';
  try {
    const res = await getTaskDetail(taskId.value, userId.value);
    task.value = res.task;
    processInstance.value = res.processInstance;
    activityInstances.value = res.activityInstances || [];
    canHandle.value = !!res.canHandle && mode.value !== 'done';
    formHint.value = res.form?.hint || '未绑定动态表单';
  } catch (e: any) {
    error.value = e?.message || String(e);
  } finally {
    loading.value = false;
  }
}

async function onApprove() {
  if (!task.value?.taskId) return;
  try {
    const { value } = await ElMessageBox.prompt('办理意见（可选）', '同意', {
      confirmButtonText: '同意',
      cancelButtonText: '取消',
      inputValue: comment.value,
      inputPlaceholder: '请输入办理意见',
    });
    comment.value = value || '';
  } catch {
    return;
  }

  submitting.value = true;
  try {
    const user = currentUser();
    const res = await runTask({
      taskId: task.value.taskId,
      userId: user.userId,
      userName: user.userName,
      comment: comment.value || undefined,
    });
    if (!res.ok) {
      ElMessage.error(res.message || res.status || '办理失败');
      return;
    }
    ElMessage.success('已同意');
    await router.push('/todo');
  } catch (e: any) {
    ElMessage.error(e?.message || String(e));
  } finally {
    submitting.value = false;
  }
}

async function onReject() {
  if (!task.value?.taskId) return;
  try {
    const { value } = await ElMessageBox.prompt('驳回意见', '驳回', {
      confirmButtonText: '驳回',
      cancelButtonText: '取消',
      inputValue: comment.value,
      inputPlaceholder: '请输入驳回意见',
      inputValidator: (v) => (!!v?.trim() ? true : '请填写驳回意见'),
    });
    comment.value = value || '';
  } catch {
    return;
  }

  submitting.value = true;
  try {
    const user = currentUser();
    const res = await rejectTask({
      taskId: task.value.taskId,
      userId: user.userId,
      userName: user.userName,
      comment: comment.value || undefined,
    });
    if (!res.ok) {
      ElMessage.error(res.message || res.status || '驳回失败');
      return;
    }
    ElMessage.success('已驳回');
    await router.push('/todo');
  } catch (e: any) {
    ElMessage.error(e?.message || String(e));
  } finally {
    submitting.value = false;
  }
}

function goBack() {
  router.push(mode.value === 'done' ? '/done' : '/todo');
}

onMounted(async () => {
  await ensureUsers();
  await load();
});
</script>

<template>
  <div class="handle" v-loading="loading">
    <el-alert
      v-if="error"
      :title="error"
      type="error"
      show-icon
      :closable="false"
      class="handle__alert"
    />

    <section class="panel handle__card">
      <div class="handle__head">
        <div class="handle__head-top">
          <span class="handle__sn">
            编号：{{ field(processInstance, 'bizPK', 'BizPK') || field(task, 'bizPK') || '-' }}
          </span>
          <div class="handle__actions">
            <template v-if="showToolbar">
              <el-button type="primary" :loading="submitting" @click="onApprove">同意</el-button>
              <el-button type="danger" plain :loading="submitting" @click="onReject">驳回</el-button>
            </template>
            <el-button link :loading="loading" @click="load">刷新</el-button>
            <el-button link @click="goBack">返回</el-button>
          </div>
        </div>
        <el-divider />
        <div class="handle__title-row">
          <h1 class="handle__title">{{ displayTitle }}</h1>
          <el-tag
            v-if="Number(task?.hurry) > 0"
            type="danger"
            size="small"
            effect="plain"
          >
            急
          </el-tag>
          <el-tag :type="processStateTag.type" size="small" effect="light">
            {{ processStateTag.label }}
          </el-tag>
        </div>
        <div class="handle__meta">
          <span>
            {{ field(processInstance, 'createdUserName', 'CreatedUserName') || '-' }}
          </span>
          <span class="muted">
            {{ formatTime(field(processInstance, 'createdDateTime', 'CreatedDateTime')) }} 提交
          </span>
          <span v-if="task?.activityName" class="muted">
            当前节点 · {{ task.activityName }}
          </span>
          <span v-if="!showToolbar" class="muted">（只读查看）</span>
        </div>
      </div>

      <el-tabs v-model="activeTab" class="handle__tabs">
        <el-tab-pane label="审批详情" name="form">
          <div class="handle__pane">
            <el-alert
              type="info"
              :closable="false"
              show-icon
              :title="formHint"
              class="handle__form-hint"
            />
            <el-descriptions :column="2" border class="handle__biz">
              <el-descriptions-item label="流程名称">
                {{ field(processInstance, 'processName', 'ProcessName') || task?.processName || '-' }}
              </el-descriptions-item>
              <el-descriptions-item label="实例标题">
                {{ field(processInstance, 'title', 'Title') || task?.title || '-' }}
              </el-descriptions-item>
              <el-descriptions-item label="业务通道">
                {{ field(processInstance, 'bizChannel', 'BizChannel') || task?.bizChannel || '-' }}
              </el-descriptions-item>
              <el-descriptions-item label="业务单号">
                {{ field(processInstance, 'bizPK', 'BizPK') || task?.bizPK || '-' }}
              </el-descriptions-item>
              <el-descriptions-item label="业务编码">
                {{ field(processInstance, 'bizCode', 'BizCode') || task?.bizCode || '-' }}
              </el-descriptions-item>
              <el-descriptions-item label="业务名称">
                {{ field(processInstance, 'bizName', 'BizName') || '-' }}
              </el-descriptions-item>
              <el-descriptions-item label="ProcessId">
                {{ field(processInstance, 'processId', 'ProcessId') || task?.processId || '-' }}
              </el-descriptions-item>
              <el-descriptions-item label="Version">
                {{ field(processInstance, 'version', 'Version') || task?.version || '-' }}
              </el-descriptions-item>
            </el-descriptions>

            <div v-if="showToolbar" class="handle__comment">
              <div class="handle__comment-label">办理意见</div>
              <el-input
                v-model="comment"
                type="textarea"
                :rows="3"
                placeholder="同意 / 驳回时可填写意见（会写入 Conditions.Comment）"
              />
            </div>
            <div v-else-if="task?.msg" class="handle__comment">
              <div class="handle__comment-label">历史意见</div>
              <div>{{ task.msg }}</div>
            </div>
          </div>
        </el-tab-pane>

        <el-tab-pane label="流程记录" name="record">
          <div class="handle__pane">
            <el-timeline v-if="activityInstances.length">
              <el-timeline-item
                v-for="a in activityInstances"
                :key="String(field(a, 'activityInstanceId', 'ActivityInstanceId'))"
                :timestamp="formatTime(field(a, 'createdDateTime', 'CreatedDateTime'))"
                placement="top"
                :type="timelineType(a)"
              >
                <div class="handle__tl-title">
                  {{ field(a, 'activityName', 'ActivityName') || field(a, 'activityId', 'ActivityId') }}
                  <el-tag size="small" effect="plain">{{ activityStateMeta(a).label }}</el-tag>
                </div>
                <div class="handle__tl-sub">
                  <span v-if="field(a, 'signNames', 'SignNames')">
                    办理人 {{ field(a, 'signNames', 'SignNames') }}
                  </span>
                  <span v-if="field(a, 'endedUserName', 'EndedUserName')">
                    · 完成人 {{ field(a, 'endedUserName', 'EndedUserName') }}
                  </span>
                  <span v-if="field(a, 'endedDateTime', 'EndedDateTime')">
                    · {{ formatTime(field(a, 'endedDateTime', 'EndedDateTime')) }}
                  </span>
                </div>
              </el-timeline-item>
            </el-timeline>
            <el-empty v-else description="暂无活动记录" :image-size="72" />
          </div>
        </el-tab-pane>
      </el-tabs>
    </section>
  </div>
</template>

<style scoped>
.handle__alert { margin-bottom: 0.75rem; }
.handle__card { padding-top: 0.75rem; }
.handle__head-top {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
  flex-wrap: wrap;
}
.handle__sn { color: #6b7280; font-size: 0.9rem; }
.handle__actions { display: flex; gap: 0.5rem; flex-wrap: wrap; align-items: center; }
.handle__title-row {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  flex-wrap: wrap;
}
.handle__title {
  margin: 0;
  font-size: 1.35rem;
  font-weight: 650;
}
.handle__meta {
  display: flex;
  gap: 0.75rem;
  flex-wrap: wrap;
  margin-top: 0.5rem;
  color: #374151;
  font-size: 0.92rem;
}
.muted { color: #9ca3af; }
.handle__tabs { margin-top: 0.25rem; }
.handle__pane { padding: 0.25rem 0 0.5rem; }
.handle__form-hint { margin-bottom: 0.75rem; }
.handle__biz { margin-bottom: 1rem; }
.handle__comment-label {
  font-size: 0.9rem;
  color: #4b5563;
  margin-bottom: 0.35rem;
}
.handle__tl-title {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  font-weight: 600;
}
.handle__tl-sub {
  margin-top: 0.25rem;
  color: #6b7280;
  font-size: 0.88rem;
}
</style>
