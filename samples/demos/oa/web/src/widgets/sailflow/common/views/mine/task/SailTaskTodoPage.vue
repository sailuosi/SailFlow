<template>
  <formcard title="我的待办" width="" flex stretch>
    <template #toolbar>
      <div class="sf-formcard-toolbar">
        <el-input
          v-model="keyword"
          clearable
          placeholder="应用名称"
          style="width: 200px"
          @keyup.enter="reload"
        />
        <el-button :loading="loading" @click="reload">刷新</el-button>
        <el-button type="primary" @click="router.push('/sail/process-create')">发起流程</el-button>
      </div>
    </template>

    <div class="sf-todo-body">
    <div class="sf-todo-stats">
      <button
        v-for="item in statItems"
        :key="item.key"
        type="button"
        class="sf-todo-stat"
        :class="[item.tone, { 'is-active': dueFilter === item.filter }]"
        @click="onStatClick(item)"
      >
        <div class="sf-todo-stat__num">{{ item.value }}</div>
        <div class="sf-todo-stat__label">{{ item.label }}</div>
        <div class="sf-todo-stat__hint">{{ item.hint }}</div>
      </button>
    </div>

    <flexpan :flex="true" height="100%">
      <template #default="p">
        <vclist
          :list="mlist"
          :total="total"
          :para="queryParams"
          :height="p.height"
          :flex="true"
          query
          :orderCol="listFace === 'table'"
          :stripe="true"
          empty-text="暂无待办"
          v-loading="loading"
          v-model:face="listFace"
          faceKey="SailTaskTodoPage"
          @query="getlist"
        >
          <template #card="{ list }">
            <div v-if="!list?.length" class="sf-todo-empty">暂无待办</div>
            <div v-else class="sf-todo-grid">
              <article
                v-for="(row, idx) in list"
                :key="rowKey(row, idx)"
                class="sf-todo-card"
                :class="priorityClass(row)"
                @click="goDetail(row)"
              >
                <span v-if="isOverdue(row)" class="sf-todo-card__flag">已超时</span>
                <div class="sf-todo-card__top">
                  <span class="sf-todo-card__tag">{{ categoryLabel(row) }}</span>
                  <span class="sf-todo-card__pri" :class="priorityClass(row)">● {{ priorityLabel(row) }}</span>
                </div>
                <div class="sf-todo-card__title">{{ titleOf(row) }}</div>
                <div class="sf-todo-card__node">
                  当前节点：<b>{{ field(row, 'ActivityName', 'activityName') || '-' }}</b>
                </div>
                <div class="sf-todo-card__meta">
                  发起人 {{ starterName(row) }}
                  <template v-if="starterDept(row)"> · {{ starterDept(row) }}</template>
                  <template v-if="bizNo(row)"> · 单号 {{ bizNo(row) }}</template>
                </div>
                <div class="sf-todo-card__foot" @click.stop>
                  <span class="sf-todo-card__deadline" :class="deadlineClass(row)">{{ deadlineText(row) }}</span>
                  <el-button type="primary" size="small" @click="goDetail(row)">办理</el-button>
                </div>
              </article>
            </div>
          </template>

          <vccol field="op" caption="操作" width="80px" type="text" disabled align="center" headerAlign="center">
            <template #default="{ row }">
              <el-link type="primary" @click="goDetail(row)">办理</el-link>
            </template>
          </vccol>
          <vccol field="Title" caption="标题" min-width="160px" type="text" align="left" headerAlign="left">
            <template #default="{ row }">
              {{ titleOf(row) }}
            </template>
          </vccol>
          <vccol field="ActivityName" caption="节点" min-width="120px" type="text" align="left" headerAlign="left" />
          <vccol field="Hurry" caption="缓急" width="88px" type="text" disabled align="center" headerAlign="center">
            <template #default="{ row }">
              <el-tag
                v-if="Number(row?.Hurry ?? row?.hurry) > 0"
                type="danger"
                size="small"
                effect="plain"
              >
                {{ hurryLabel(row?.Hurry ?? row?.hurry) }}
              </el-tag>
              <span v-else class="sf-hurry-none">无</span>
            </template>
          </vccol>
          <vccol field="StarterDisplayName" caption="发起人" width="120px" type="text" disabled align="left" headerAlign="left">
            <template #default="{ row }">
              <div>{{ starterName(row) }}</div>
              <div v-if="starterDept(row)" class="sf-person-dept">{{ starterDept(row) }}</div>
            </template>
          </vccol>
          <vccol field="BizPK" caption="业务单号" min-width="140px" type="text" align="left" headerAlign="left" />
          <vccol field="ActiveAt" caption="到达时间" width="168px" type="datetime" align="left" headerAlign="left" />
        </vclist>
      </template>
    </flexpan>
    </div>
  </formcard>
</template>

<script setup>
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import formcard from '@/ui/panels/formcard.vue';
import flexpan from '@/ui/common/flexpan.vue';
import vclist from '@/ui/common/vclist/vclist.vue';
import vccol from '@/ui/common/vclist/vccol.vue';
import { querySailTodoList, querySailTodoSummary } from '@sail/api/workbench';
import { openSailTask } from '@sail/form-bind/openSailTask';
import { personDept, personName } from '@sail/utils/personDisplay';
import { hurryLabel } from '@sail/utils/rowPara';
import { unpackSailResult } from '@sail/utils/sailResult';

defineOptions({ name: 'SailTaskTodoPage' });

function starterName(row) {
  return personName(row, 'StarterDisplayName', 'CreatedUserName');
}
function starterDept(row) {
  return personDept(row, 'StarterDeptName');
}
function field(row, ...keys) {
  if (!row) return '';
  for (const k of keys) {
    const v = row[k];
    if (v != null && String(v).trim()) return String(v).trim();
  }
  return '';
}
function titleOf(row) {
  return field(row, 'Title', 'title', 'ProcessName', 'processName', 'BizChannel', 'bizChannel') || '-';
}
function categoryLabel(row) {
  return field(row, 'ProcessName', 'processName', 'BizChannel', 'bizChannel') || '流程';
}
function bizNo(row) {
  return field(row, 'BizCode', 'bizCode', 'BizPK', 'bizPK');
}
function rowKey(row, idx) {
  return field(row, 'TaskId', 'taskId', 'Id', 'id') || String(idx);
}
function parseTime(v) {
  if (v == null || v === '') return null;
  const d = v instanceof Date ? v : new Date(v);
  return Number.isNaN(d.getTime()) ? null : d;
}
function dueOf(row) {
  return parseTime(row?.DueAt ?? row?.dueAt);
}
function hurryOf(row) {
  return Number(row?.Hurry ?? row?.hurry ?? 0) || 0;
}
function priorityClass(row) {
  const n = hurryOf(row);
  if (n >= 3) return 'pr-high';
  if (n >= 1) return 'pr-mid';
  return 'pr-low';
}
function priorityLabel(row) {
  const n = hurryOf(row);
  if (n <= 0) return '普通';
  return hurryLabel(n);
}
function isOverdue(row) {
  const due = dueOf(row);
  return !!due && due.getTime() < Date.now();
}
function isSoon(row) {
  const due = dueOf(row);
  if (!due) return false;
  const left = due.getTime() - Date.now();
  return left >= 0 && left <= 2 * 60 * 60 * 1000;
}
function formatRemain(ms) {
  const abs = Math.abs(ms);
  const mins = Math.max(1, Math.round(abs / 60000));
  if (mins < 60) return `${mins} 分钟`;
  const hours = Math.round(mins / 60);
  if (hours < 48) return `${hours} 小时`;
  return `${Math.round(hours / 24)} 天`;
}
function deadlineText(row) {
  const due = dueOf(row);
  if (!due) {
    const active = field(row, 'ActiveAt', 'activeAt');
    return active ? `到达 ${active.replace('T', ' ').slice(0, 16)}` : '无截止时间';
  }
  const left = due.getTime() - Date.now();
  if (left < 0) return `已超时 ${formatRemain(left)}`;
  return `剩余 ${formatRemain(left)}`;
}
function deadlineClass(row) {
  if (isOverdue(row)) return 'is-overdue';
  if (isSoon(row)) return 'is-soon';
  return '';
}

const router = useRouter();
const loading = ref(false);
const mlist = ref([]);
const total = ref(0);
const keyword = ref('');
const dueFilter = ref('all');
const listFace = ref('card');
const queryParams = ref({ pageSize: 12, pageNum: 1 });
const summary = ref({
  total: 0,
  soon: 0,
  overdue: 0,
  doneToday: 0,
  processKinds: 0,
  avgDoneHours: null
});

const statItems = computed(() => [
  {
    key: 'all',
    filter: 'all',
    tone: 's-total',
    value: summary.value.total,
    label: '全部待办',
    hint: `涉及 ${summary.value.processKinds || 0} 类流程`
  },
  {
    key: 'soon',
    filter: 'soon',
    tone: 's-warn',
    value: summary.value.soon,
    label: '即将超时',
    hint: '2 小时内到期'
  },
  {
    key: 'overdue',
    filter: 'overdue',
    tone: 's-danger',
    value: summary.value.overdue,
    label: '已超时',
    hint: '需优先处理'
  },
  {
    key: 'done',
    filter: '',
    tone: 's-ok',
    value: summary.value.doneToday,
    label: '今日已办',
    hint:
      summary.value.avgDoneHours != null
        ? `平均耗时 ${summary.value.avgDoneHours} 小时`
        : '查看已办列表'
  }
]);

function readSummary(res) {
  const packed = unpackSailResult(res);
  const raw = packed.entity && typeof packed.entity === 'object' ? packed.entity : res || {};
  return {
    total: Number(raw.total ?? raw.Total ?? 0),
    soon: Number(raw.soon ?? raw.Soon ?? 0),
    overdue: Number(raw.overdue ?? raw.Overdue ?? 0),
    doneToday: Number(raw.doneToday ?? raw.DoneToday ?? 0),
    processKinds: Number(raw.processKinds ?? raw.ProcessKinds ?? 0),
    avgDoneHours:
      raw.avgDoneHours ?? raw.AvgDoneHours ?? null
  };
}

const loadSummary = () => {
  querySailTodoSummary({
    keyword: keyword.value || undefined,
    mine: true
  })
    .then(res => {
      summary.value = readSummary(res);
    })
    .catch(() => {
      summary.value = { total: 0, soon: 0, overdue: 0, doneToday: 0, processKinds: 0, avgDoneHours: null };
    });
};

const getlist = () => {
  loading.value = true;
  querySailTodoList({
    pageNum: queryParams.value.pageNum,
    pageSize: queryParams.value.pageSize,
    keyword: keyword.value || undefined,
    mine: true,
    dueFilter: dueFilter.value
  })
    .then(res => {
      mlist.value = res?.Records || res?.records || res?.Items || [];
      total.value = res?.Total ?? res?.total ?? 0;
    })
    .catch(err => {
      mlist.value = [];
      total.value = 0;
      window.$message?.error?.(err?.message || String(err));
    })
    .finally(() => {
      loading.value = false;
    });
};

function reload() {
  queryParams.value.pageNum = 1;
  loadSummary();
  getlist();
}

function onStatClick(item) {
  if (item.key === 'done') {
    router.push('/sail/task-done');
    return;
  }
  dueFilter.value = item.filter || 'all';
  reload();
}

async function goDetail(row) {
  try {
    await openSailTask(router, row);
  } catch (e) {
    window.$message?.error?.(e?.message || String(e));
  }
}

onMounted(() => {
  loadSummary();
  getlist();
});
</script>

<style scoped>
.sf-hurry-none {
  color: var(--el-text-color-placeholder);
  font-size: 12px;
}
.sf-person-dept {
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.2;
}
.sf-formcard-toolbar {
  display: flex;
  gap: 8px;
  align-items: center;
  flex-wrap: wrap;
}
.sf-todo-body {
  display: flex;
  flex-direction: column;
  height: 100%;
  min-height: 0;
}
.sf-todo-body :deep(.flexpan) {
  flex: 1 1 0;
  min-height: 0;
}
.sf-todo-stats {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 14px;
  margin-bottom: 14px;
  flex: 0 0 auto;
}
.sf-todo-stat {
  position: relative;
  overflow: hidden;
  text-align: left;
  border: 1px solid #e6e9f2;
  border-radius: 14px;
  padding: 15px 18px;
  background: #fff;
  cursor: pointer;
  transition: transform 0.2s ease, box-shadow 0.2s ease, border-color 0.2s ease;
}
.sf-todo-stat::after {
  content: "";
  position: absolute;
  right: -24px;
  top: -24px;
  width: 72px;
  height: 72px;
  border-radius: 50%;
  background: #eef2ff;
  opacity: 0.7;
}
.sf-todo-stat:hover,
.sf-todo-stat.is-active {
  transform: translateY(-2px);
  box-shadow: 0 10px 26px rgba(28, 33, 48, 0.1);
  border-color: #d5dcf0;
}
.sf-todo-stat__num {
  position: relative;
  z-index: 1;
  font-size: 26px;
  font-weight: 700;
  line-height: 1.2;
}
.sf-todo-stat__label,
.sf-todo-stat__hint {
  position: relative;
  z-index: 1;
}
.sf-todo-stat__label {
  font-size: 12.5px;
  color: #6b7284;
}
.sf-todo-stat__hint {
  margin-top: 2px;
  font-size: 11.5px;
  color: #9aa2b1;
}
.sf-todo-stat.s-total .sf-todo-stat__num { color: #4a6cf7; }
.sf-todo-stat.s-warn .sf-todo-stat__num { color: #f5a623; }
.sf-todo-stat.s-danger .sf-todo-stat__num { color: #f5544c; }
.sf-todo-stat.s-ok .sf-todo-stat__num { color: #28c76f; }
.sf-todo-empty {
  padding: 48px 0;
  text-align: center;
  color: #9aa2b1;
}
.sf-todo-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(310px, 1fr));
  gap: 16px;
  padding: 4px 2px 12px;
}
.sf-todo-card {
  position: relative;
  overflow: hidden;
  background: #fff;
  border: 1px solid #e6e9f2;
  border-radius: 14px;
  padding: 16px 18px 14px 22px;
  box-shadow: 0 1px 3px rgba(28, 33, 48, 0.06);
  cursor: pointer;
  transition: transform 0.2s ease, box-shadow 0.2s ease, border-color 0.2s ease;
}
.sf-todo-card::before {
  content: "";
  position: absolute;
  left: 0;
  top: 0;
  bottom: 0;
  width: 4px;
  background: #28c76f;
}
.sf-todo-card.pr-high::before { background: #f5544c; }
.sf-todo-card.pr-mid::before { background: #f5a623; }
.sf-todo-card:hover {
  transform: translateY(-4px);
  box-shadow: 0 10px 26px rgba(28, 33, 48, 0.1);
  border-color: #d5dcf0;
}
.sf-todo-card__flag {
  position: absolute;
  top: 0;
  right: 0;
  background: #f5544c;
  color: #fff;
  font-size: 11px;
  padding: 2px 9px;
  border-radius: 0 14px 0 10px;
  font-weight: 600;
}
.sf-todo-card__top {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 10px;
}
.sf-todo-card__tag {
  font-size: 11.5px;
  padding: 2px 9px;
  border-radius: 6px;
  background: #eef2ff;
  color: #4a6cf7;
}
.sf-todo-card__pri {
  margin-left: auto;
  font-size: 11.5px;
  font-weight: 700;
}
.sf-todo-card__pri.pr-high { color: #f5544c; }
.sf-todo-card__pri.pr-mid { color: #f5a623; }
.sf-todo-card__pri.pr-low { color: #9aa2b1; }
.sf-todo-card__title {
  font-size: 15.5px;
  font-weight: 700;
  letter-spacing: 0.2px;
}
.sf-todo-card__node {
  margin-top: 5px;
  font-size: 12.5px;
  color: #6b7284;
}
.sf-todo-card__node b {
  color: #4a6cf7;
  font-weight: 600;
}
.sf-todo-card__meta {
  margin-top: 8px;
  font-size: 12px;
  color: #9aa2b1;
}
.sf-todo-card__foot {
  display: flex;
  align-items: center;
  gap: 10px;
  margin-top: 14px;
  padding-top: 12px;
  border-top: 1px dashed #e6e9f2;
}
.sf-todo-card__deadline {
  font-size: 12.5px;
  color: #6b7284;
}
.sf-todo-card__deadline.is-soon { color: #f5a623; }
.sf-todo-card__deadline.is-overdue { color: #f5544c; }
.sf-todo-card__foot .el-button {
  margin-left: auto;
}
@media (max-width: 960px) {
  .sf-todo-stats {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}
@media (max-width: 640px) {
  .sf-todo-stats {
    grid-template-columns: 1fr;
  }
}
</style>
