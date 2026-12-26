<template>
  <div class="sf-surr-todos" v-loading="loading">
    <header class="sf-surr-todos__head">
      <h3>{{ mode === 'agent' ? '我作为代理人办理' : '他人代我办理' }}</h3>
      <span>{{ mode === 'agent' ? '打开中的代办席' : '原待办仍挂在我名下' }}</span>
    </header>
    <div v-if="mlist.length" class="sf-surr-grid">
      <article v-for="row in mlist" :key="taskId(row)" class="sf-surr-todo">
        <div class="sf-surr-todo__top">
          <div class="sf-surr-todo__icon">{{ glyphOf(processName(row)) }}</div>
          <div>
            <div class="sf-surr-todo__name">{{ titleOf(row) }}</div>
            <div class="sf-surr-todo__meta">{{ processName(row) }} · {{ activityName(row) }}</div>
          </div>
        </div>
        <div class="sf-surr-todo__tags">
          <span>{{ peerCaption }} {{ peerName(row) }}</span>
          <span>接收 {{ timeText(row) }}</span>
        </div>
        <div class="sf-surr-todo__go">
          <span>打开流程详情</span>
          <el-button link type="primary" @click="goDetail(row)">查看</el-button>
        </div>
      </article>
    </div>
    <el-empty v-else :description="emptyText" :image-size="72" />
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import { queryAgentTodoPage, queryProxiedTodoPage } from '@sail/api/surrogate';
import { formatTime } from '@sail/utils/formatTime';
import { unpackSailResult, pickField } from '@sail/utils/sailResult';

const props = defineProps({
  /** 'agent' = 我的代理；'proxied' = 被代理的 */
  mode: { type: String, required: true }
});

const emit = defineEmits<{ total: [value: number] }>();

defineOptions({ name: 'SailSurrogateTodoList' });

const router = useRouter();
const loading = ref(false);
const mlist = ref<Record<string, unknown>[]>([]);

const emptyText = computed(() =>
  props.mode === 'agent' ? '暂无代理办理中的待办' : '暂无被他人代理的待办'
);
const peerCaption = computed(() => (props.mode === 'agent' ? '原处理者' : '代理人'));

function taskId(row: Record<string, unknown>) {
  return String(pickField(row, 'TaskId', 'taskId', 'Id', 'id') || '');
}
function titleOf(row: Record<string, unknown>) {
  return String(pickField(row, 'Title', 'title', 'ProcessName', 'processName') || '-');
}
function processName(row: Record<string, unknown>) {
  return String(pickField(row, 'ProcessName', 'processName') || '-');
}
function activityName(row: Record<string, unknown>) {
  return String(pickField(row, 'ActivityName', 'activityName') || '-');
}
function timeText(row: Record<string, unknown>) {
  const raw = pickField(row, 'ActiveAt', 'activeAt', 'CreatedDateTime', 'createdDateTime');
  const s = formatTime(raw);
  return s === '-' ? '—' : s.slice(5, 16);
}
function glyphOf(name: string) {
  const hit = String(name || '').match(/[\u4e00-\u9fff]/);
  return hit ? hit[0] : (name || '?').slice(0, 1).toUpperCase();
}

function peerName(row: Record<string, unknown>) {
  if (props.mode === 'agent') {
    return String(pickField(row, 'ProxySignId', 'proxySignId') || '-');
  }
  return String(pickField(row, 'SignName', 'signName', 'SignId', 'signId') || '-');
}

const api = () => (props.mode === 'agent' ? queryAgentTodoPage : queryProxiedTodoPage);

async function getlist() {
  loading.value = true;
  try {
    const res = await api()({ pageIndex: 1, pageSize: 200 });
    const r = unpackSailResult<Record<string, unknown>[]>(res);
    mlist.value = Array.isArray(r.entity) ? r.entity : [];
    emit('total', Number(r.total || mlist.value.length || 0));
  } catch (err: any) {
    mlist.value = [];
    emit('total', 0);
    ElMessage.error(err?.message || String(err));
  } finally {
    loading.value = false;
  }
}

async function reload() {
  await getlist();
}

function goDetail(row: Record<string, unknown>) {
  router.push({
    path: '/sail/process-detail',
    query: {
      taskId: taskId(row),
      processInstanceId: String(pickField(row, 'ProcessInstanceId', 'processInstanceId') || '') || undefined
    }
  });
}

watch(
  () => props.mode,
  () => reload()
);

onMounted(getlist);

defineExpose({ reload });
</script>

<style scoped>
.sf-surr-todos { min-height: 0; }
.sf-surr-todos__head {
  display: flex;
  justify-content: space-between;
  align-items: baseline;
  margin-bottom: 10px;
}
.sf-surr-todos__head h3 {
  margin: 0;
  font-size: 14px;
}
.sf-surr-todos__head span {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.sf-surr-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
  gap: 12px;
}
.sf-surr-todo {
  display: flex;
  flex-direction: column;
  gap: 10px;
  padding: 14px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-bg-color);
}
.sf-surr-todo__top {
  display: grid;
  grid-template-columns: 42px 1fr;
  gap: 10px;
  align-items: start;
}
.sf-surr-todo__icon {
  width: 42px;
  height: 42px;
  border-radius: 12px;
  background: #2f6fed;
  color: #fff;
  display: flex;
  align-items: center;
  justify-content: center;
  font-weight: 700;
}
.sf-surr-todo__name {
  font-size: 15px;
  font-weight: 600;
}
.sf-surr-todo__meta,
.sf-surr-todo__go span {
  margin-top: 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.sf-surr-todo__tags {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}
.sf-surr-todo__tags span {
  padding: 2px 7px;
  border-radius: 999px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  font-size: 11px;
}
.sf-surr-todo__go {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding-top: 8px;
  border-top: 1px dashed var(--el-border-color-lighter);
}
</style>
